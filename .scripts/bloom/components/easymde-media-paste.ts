// Uploads the images pasted in the EasyMDE editors (the "Wysiwyg" editors of the Markdown part and field) to the Media
// library, or ignores them, as configured for each editor, as trumbowyg-media-paste does for the HTML editors.
//
// Without a [data-paste-image-mode] ancestor the mode is "Default", and the editor is left as is: EasyMDE doesn't insert
// pasted images. In "Media" and "Disabled" modes, only a paste holding image files and no text is handled. A paste that
// also holds text is left to the editor, which inserts the text.
//
// EasyMDE's own uploadImage option isn't used: it also takes over every drop in the editor, which would prevent moving
// text by drag and drop, and uploads the images of the pastes holding text.

import { SeverityLevel } from "../services/notifications/interfaces";
import {
    acquireForm,
    formatUploadProgress,
    getPastedImageFiles,
    getPasteImageConfigOf,
    localize,
    releaseForm,
    renamePastedFile,
    showStatusAfter,
    validateFile,
    type MediaPasteUploader,
    type PasteImageConfig,
} from "./trumbowyg-media-paste";

export type { MediaPasteUploader } from "./trumbowyg-media-paste";

type Position = { line: number; ch: number };

interface TextMarker {
    find(): { from: Position; to: Position } | undefined;
    clear(): void;
}

/** The members of a CodeMirror 5 editor this module uses. */
export interface EasyMdeCodeMirror {
    on(event: "paste", handler: (cm: EasyMdeCodeMirror, event: ClipboardEvent) => void): void;
    getCursor(start?: "from" | "to" | "head" | "anchor"): Position;
    getSelection(): string;
    getValue(): string;
    indexFromPos(position: Position): number;
    replaceSelection(text: string): void;
    replaceRange(text: string, from: Position, to?: Position): void;
    markText(from: Position, to: Position, options?: { atomic?: boolean; className?: string; title?: string }): TextMarker;
    getWrapperElement(): HTMLElement;
    /** Writes the text of the editor to its textarea. */
    save(): void;
}

/** The members of an EasyMDE instance this module uses. */
export interface EasyMdeEditor {
    element: HTMLTextAreaElement;
    codemirror: EasyMdeCodeMirror;
}

// Shown in place of each image while it uploads.
const Placeholder = "…";

/** An image uploading, and the text its paste replaced, written to the textarea in place of its placeholder. */
interface PendingImage {
    marker: TextMarker;
    replaced: string;
    /** The title of the placeholder, with the progress of the upload. */
    title?: string;
}

const showStatus = (cm: EasyMdeCodeMirror, messages: string[], severity: SeverityLevel) => {
    const wrapper = cm.getWrapperElement();

    showStatusAfter(wrapper.closest(".EasyMDEContainer") ?? wrapper, "easymde-paste-status", messages, severity);
};

// The placeholders are never saved, nor sent to the content preview: the textarea, which EasyMDE writes on every change
// and on submit, gets the text of the editor with the text each paste replaced in place of its placeholders.
const keepPlaceholdersOutOfTextarea = (editor: EasyMdeEditor, pending: Set<PendingImage>) => {
    const cm = editor.codemirror;
    const save = cm.save;

    cm.save = function () {
        save.call(cm);

        if (pending.size === 0) {
            return;
        }

        let value = cm.getValue();
        const ranges = Array.from(pending)
            .map((image) => ({ range: image.marker.find(), replaced: image.replaced }))
            .filter((item): item is { range: { from: Position; to: Position }; replaced: string } => !!item.range)
            .map((item) => ({
                from: cm.indexFromPos(item.range.from),
                to: cm.indexFromPos(item.range.to),
                replaced: item.replaced,
            }))
            .sort((a, b) => b.from - a.from);

        for (const range of ranges) {
            value = value.slice(0, range.from) + range.replaced + value.slice(range.to);
        }

        editor.element.value = value;
    };
};

// Each image gets a placeholder at the caret, replacing the selection as a paste does, so that the images keep their
// order and the text typed while they upload stays after them. The selection is kept with the first image.
const insertPlaceholders = (cm: EasyMdeCodeMirror, count: number, pending: Set<PendingImage>): PendingImage[] => {
    const images: PendingImage[] = [];
    const selection = cm.getSelection();

    for (let i = 0; i < count; i++) {
        const from = cm.getCursor("from");
        cm.replaceSelection(Placeholder);
        const image = {
            marker: cm.markText(from, cm.getCursor(), { atomic: true, className: "easymde-paste-pending" }),
            replaced: i === 0 ? selection : "",
        };
        images.push(image);
        pending.add(image);
    }

    // Written again, now that the placeholders are known.
    cm.save();

    return images;
};

// Shows the progress of an upload in the title of its placeholder, which is marked again since a marker keeps its title.
const setPlaceholderTitle = (cm: EasyMdeCodeMirror, image: PendingImage, title: string) => {
    const range = image.marker.find();

    if (!range || image.title === title) {
        return;
    }

    image.marker.clear();
    image.marker = cm.markText(range.from, range.to, { atomic: true, className: "easymde-paste-pending", title });
    image.title = title;
};

// Replaces the placeholder of an image, once it no longer is pending, so that the textarea gets the new text.
const replacePlaceholder = (
    cm: EasyMdeCodeMirror,
    pending: Set<PendingImage>,
    image: PendingImage,
    text: string,
): boolean => {
    const range = image.marker.find();
    image.marker.clear();
    pending.delete(image);

    if (!range) {
        return false;
    }

    cm.replaceRange(text, range.from, range.to);

    return true;
};

const uploadPastedImages = async (
    editor: EasyMdeEditor,
    config: PasteImageConfig,
    files: File[],
    uploader: MediaPasteUploader,
    pending: Set<PendingImage>,
) => {
    const cm = editor.codemirror;
    const status = (messages: string[], severity: SeverityLevel) => showStatus(cm, messages, severity);

    if (!uploader.isAvailable()) {
        status([localize("PasteUnavailable")], SeverityLevel.Error);
        return;
    }

    const form = editor.element.closest("form");
    const images = insertPlaceholders(cm, files.length, pending);
    const errors: string[] = [];
    let uploaded = 0;

    // The text the paste replaced is put back when its image can't be inserted, so that a failed paste doesn't lose it.
    const dropPlaceholder = (image: PendingImage) => replacePlaceholder(cm, pending, image, image.replaced);

    acquireForm(form, editor, (message) => status([message], SeverityLevel.Warn));
    status([localize("PasteUploading")], SeverityLevel.Info);

    try {
        // One upload at a time, in the order of the images.
        for (let i = 0; i < files.length; i++) {
            const invalid = validateFile(files[i]);

            if (invalid) {
                dropPlaceholder(images[i]);
                errors.push(invalid);
                continue;
            }

            try {
                const result = await uploader.upload(renamePastedFile(files[i]), config.folder, {
                    onProgress: (bytesUploaded, bytesTotal) =>
                        setPlaceholderTitle(cm, images[i], formatUploadProgress(bytesUploaded, bytesTotal)),
                });

                // As the Insert Image button of the editors.
                if (replacePlaceholder(cm, pending, images[i], ` [image]${result.filePath}[/image]`)) {
                    uploaded++;
                } else {
                    // The placeholder was removed while uploading (undo, deleted): the file is kept.
                    errors.push(localize("PasteNotInserted", result.filePath));
                }
            } catch (error) {
                dropPlaceholder(images[i]);
                errors.push(localize("PasteUploadFailed", error instanceof Error ? error.message : String(error)));
            }
        }
    } finally {
        images.filter((image) => pending.has(image)).forEach((image) => replacePlaceholder(cm, pending, image, ""));
        releaseForm(form, editor);
    }

    if (errors.length > 0) {
        status(errors, SeverityLevel.Error);
    } else if (uploaded > 0) {
        status([localize("PasteUploaded")], SeverityLevel.Success);
    }
};

/**
 * Handles the images pasted in an EasyMDE editor, as configured by its [data-paste-image-mode] ancestor.
 *
 * @returns false when the editor is in "Default" mode, and is left as is.
 */
export default function initEasyMdeMediaPaste(editor: EasyMdeEditor, uploader: MediaPasteUploader): boolean {
    const config = getPasteImageConfigOf(editor.element);

    if (config.mode === "Default") {
        return false;
    }

    const pending = new Set<PendingImage>();
    keepPlaceholdersOutOfTextarea(editor, pending);

    // CodeMirror skips its own paste when a handler prevents it.
    editor.codemirror.on("paste", (cm, event) => {
        const files = getPastedImageFiles(event.clipboardData);

        if (!files) {
            return;
        }

        event.preventDefault();

        if (config.mode === "Disabled") {
            showStatus(cm, [localize("PasteIgnored")], SeverityLevel.Warn);
            return;
        }

        void uploadPastedImages(editor, config, files, uploader, pending);
    });

    return true;
}
