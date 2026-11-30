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
    replaceSelection(text: string): void;
    replaceRange(text: string, from: Position, to?: Position): void;
    markText(from: Position, to: Position, options?: { atomic?: boolean; className?: string }): TextMarker;
    getWrapperElement(): HTMLElement;
}

/** The members of an EasyMDE instance this module uses. */
export interface EasyMdeEditor {
    element: HTMLTextAreaElement;
    codemirror: EasyMdeCodeMirror;
}

// Shown in place of each image while it uploads.
const Placeholder = "…";

const showStatus = (cm: EasyMdeCodeMirror, messages: string[], severity: SeverityLevel) => {
    const wrapper = cm.getWrapperElement();

    showStatusAfter(wrapper.closest(".EasyMDEContainer") ?? wrapper, "easymde-paste-status", messages, severity);
};

// Each image gets a placeholder at the caret, replacing the selection as a paste does, so that the images keep their
// order and the text typed while they upload stays after them.
const insertPlaceholders = (cm: EasyMdeCodeMirror, count: number): TextMarker[] => {
    const markers: TextMarker[] = [];

    for (let i = 0; i < count; i++) {
        const from = cm.getCursor("from");
        cm.replaceSelection(Placeholder);
        markers.push(cm.markText(from, cm.getCursor(), { atomic: true, className: "easymde-paste-pending" }));
    }

    return markers;
};

const replaceMarker = (cm: EasyMdeCodeMirror, marker: TextMarker, text: string): boolean => {
    const range = marker.find();
    marker.clear();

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
) => {
    const cm = editor.codemirror;
    const status = (messages: string[], severity: SeverityLevel) => showStatus(cm, messages, severity);

    if (!uploader.isAvailable()) {
        status([localize("PasteUnavailable")], SeverityLevel.Error);
        return;
    }

    const form = editor.element.closest("form");
    // The text the paste replaces is put back in place of the first image that can't be inserted, so that a failed
    // paste doesn't lose it.
    let replaced = cm.getSelection();
    const markers = insertPlaceholders(cm, files.length);
    const errors: string[] = [];
    let uploaded = 0;

    const dropMarker = (marker: TextMarker) => {
        if (replaceMarker(cm, marker, replaced)) {
            replaced = "";
        }
    };

    acquireForm(form, editor, (message) => status([message], SeverityLevel.Warn));
    status([localize("PasteUploading")], SeverityLevel.Info);

    try {
        // One upload at a time, in the order of the images.
        for (let i = 0; i < files.length; i++) {
            const invalid = validateFile(files[i]);

            if (invalid) {
                dropMarker(markers[i]);
                errors.push(invalid);
                continue;
            }

            try {
                const result = await uploader.upload(renamePastedFile(files[i]), config.folder);

                // As the Insert Image button of the editors.
                if (replaceMarker(cm, markers[i], ` [image]${result.filePath}[/image]`)) {
                    uploaded++;
                } else {
                    // The placeholder was removed while uploading (undo, deleted): the file is kept.
                    errors.push(localize("PasteNotInserted", result.filePath));
                }
            } catch (error) {
                dropMarker(markers[i]);
                errors.push(localize("PasteUploadFailed", error instanceof Error ? error.message : String(error)));
            }
        }
    } finally {
        markers.forEach((marker) => replaceMarker(cm, marker, ""));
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

        void uploadPastedImages(editor, config, files, uploader);
    });

    return true;
}
