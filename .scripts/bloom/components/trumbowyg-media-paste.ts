// Uploads the images pasted in the Trumbowyg editors (the "Trumbowyg" and "Wysiwyg" editors of the HTML part and field)
// to the Media library, or ignores them, as configured for each editor.
//
// The mode of an editor comes from the nearest [data-paste-image-mode] ancestor of its textarea, rendered by the Media
// wrapper of the editor. Without it the mode is "Default", and the editor keeps Trumbowyg's own behavior: the pasteImage
// plugin inserts the images as Base64 data. Trumbowyg's plugins are registered globally, so the decision is taken for
// each editor in the shouldInit hooks of the plugins.
//
// In "Media" and "Disabled" modes, only a paste holding image files and no text is handled. A paste that also holds
// text (e.g. a selection copied from Word) is left to the editor, without the Base64 images of pasteImage.

import { SeverityLevel } from "../services/notifications/interfaces";

/** How an editor handles the images pasted from the clipboard, as PasteImageMode on the server. */
export type PasteImageMode = "Default" | "Media" | "Disabled";

/** How an uploaded image is inserted: as an [image] shortcode, or as an img element with its URL. */
export type PasteImageInsert = "shortcode" | "url";

export interface PasteImageConfig {
    mode: PasteImageMode;
    folder: string;
    insert: PasteImageInsert;
}

/** A file uploaded to the Media library. */
export interface UploadedMediaFile {
    filePath: string;
    url: string;
    name?: string;
}

/** Uploads the pasted images, usually through the picker-api of the Media module. */
export interface MediaPasteUploader {
    /** Whether the Media library can upload files, checked on every paste. */
    isAvailable(): boolean;
    /** Uploads one file to a folder of the Media library. */
    upload(file: File, folder: string): Promise<UploadedMediaFile>;
}

interface JQueryLike {
    0?: HTMLElement;
    val(): string;
    val(value: string): unknown;
    trigger?(eventName: string): unknown;
}

/** The members of a Trumbowyg instance this plugin uses. */
export interface TrumbowygEditor {
    $ta: JQueryLike;
    $ed: JQueryLike;
    $c?: JQueryLike;
    $box?: JQueryLike;
    doc?: Document;
    pasteHandlers: ((event: Event | { originalEvent?: Event }) => void)[];
    syncCode(force?: boolean): void;
    syncTextarea(): void;
}

interface TrumbowygPlugin {
    shouldInit?: (editor: TrumbowygEditor) => boolean;
    init: (editor: TrumbowygEditor) => void;
}

interface TrumbowygJQuery {
    trumbowyg?: {
        plugins?: Record<string, TrumbowygPlugin>;
    };
}

declare global {
    interface Window {
        __orchardCoreTrumbowygMediaPaste?: boolean;
    }
}

const MarkerAttribute = "data-oc-paste";

const extensionsByType: Record<string, string> = {
    "image/png": "png",
    "image/jpeg": "jpg",
    "image/gif": "gif",
    "image/webp": "webp",
    "image/bmp": "bmp",
};

const defaultStrings: Record<string, string> = {
    PasteUploading: "Uploading the pasted image...",
    PasteUploaded: "The pasted image was uploaded to the Media library.",
    PasteUploadFailed: "The pasted image could not be uploaded: {0}",
    PasteNotInserted: "The pasted image was uploaded to {0} but could not be inserted.",
    PasteIgnored: "Pasted images are ignored in this editor.",
    PasteUnsupportedType: "This type of image can't be pasted: {0}",
    PasteTooLarge: "The pasted image exceeds the maximum upload size of {0}.",
    PasteUnavailable: "The Media library is not available, so the pasted image can't be uploaded.",
    PasteInProgress: "Wait for the pasted images to be uploaded before saving.",
};

const getPickerConfigElement = () => document.querySelector<HTMLElement>("[data-media-picker-config]");

/** Localizes a message, with the "media-gallery" localizations rendered on the picker config element. */
export const localize = (key: string, ...args: string[]): string => {
    let strings: Record<string, string> = {};

    try {
        strings = JSON.parse(getPickerConfigElement()?.dataset.translations || "{}");
    } catch {
        // The default strings are used.
    }

    const text = strings[key] || defaultStrings[key] || key;

    return args.reduce((result, arg, index) => result.replace(`{${index}}`, arg), text);
};

const formatSize = (bytes: number): string => {
    if (bytes >= 1024 * 1024) {
        return `${Math.round((bytes / (1024 * 1024)) * 10) / 10} MB`;
    }

    return `${Math.round((bytes / 1024) * 10) / 10} KB`;
};

const newId = (): string =>
    typeof crypto !== "undefined" && typeof crypto.randomUUID === "function"
        ? crypto.randomUUID()
        : `${Date.now().toString(16)}-${Math.random().toString(16).slice(2)}`;

/** Reads the paste configuration of an editor from the nearest [data-paste-image-mode] ancestor of its textarea. */
export function getPasteImageConfig(editor: Pick<TrumbowygEditor, "$ta">): PasteImageConfig {
    return getPasteImageConfigOf(editor.$ta?.[0]);
}

/** Reads the paste configuration of an editor from the nearest [data-paste-image-mode] ancestor of an element. */
export function getPasteImageConfigOf(element: Element | null | undefined): PasteImageConfig {
    const host = element?.closest<HTMLElement>("[data-paste-image-mode]");
    const mode = host?.dataset.pasteImageMode?.toLowerCase();

    return {
        mode: mode === "media" ? "Media" : mode === "disabled" ? "Disabled" : "Default",
        folder: host?.dataset.pasteImageFolder || "",
        insert: host?.dataset.pasteImageInsert?.toLowerCase() === "url" ? "url" : "shortcode",
    };
}

/**
 * Returns the image files of a paste holding no text, in order, or null when the paste isn't only images and is left to
 * the editor.
 */
export function getPastedImageFiles(clipboardData: DataTransfer | null | undefined): File[] | null {
    if (!clipboardData) {
        return null;
    }

    if ((clipboardData.getData("text/plain") || "").trim().length > 0) {
        return null;
    }

    const files: File[] = [];
    const items = Array.from(clipboardData.items || []);

    if (items.length > 0) {
        for (const item of items) {
            if (item.kind === "file" && item.type.startsWith("image/")) {
                const file = item.getAsFile();
                if (file) {
                    files.push(file);
                }
            }
        }
    } else {
        files.push(...Array.from(clipboardData.files || []).filter((file) => file.type.startsWith("image/")));
    }

    return files.length > 0 ? files : null;
}

// ── Submit guard ─────────────────────────────────────────────────────────────

const pendingUploads = new WeakMap<HTMLFormElement, number>();
const guardedForms = new WeakMap<HTMLFormElement, (message: string) => void>();

// While a form has pending uploads, its submit is cancelled: a submit button, Enter in a field and requestSubmit() all
// raise the submit event. A direct form.submit() call raises no event and can't be blocked.
/** Blocks the submit of a form until {@link releaseForm} is called, announcing why on every attempt. */
export const acquireForm = (form: HTMLFormElement | null, announce: (message: string) => void) => {
    if (!form) {
        return;
    }

    if (!guardedForms.has(form)) {
        form.addEventListener(
            "submit",
            (event) => {
                if ((pendingUploads.get(form) ?? 0) > 0) {
                    event.preventDefault();
                    event.stopImmediatePropagation();
                    guardedForms.get(form)?.(localize("PasteInProgress"));
                }
            },
            true,
        );
    }

    guardedForms.set(form, announce);
    pendingUploads.set(form, (pendingUploads.get(form) ?? 0) + 1);
};

/** Releases a form blocked by {@link acquireForm}. */
export const releaseForm = (form: HTMLFormElement | null) => {
    if (form) {
        pendingUploads.set(form, Math.max(0, (pendingUploads.get(form) ?? 0) - 1));
    }
};

/** Whether a form has pasted images still uploading. */
export function hasPendingPasteUploads(form: HTMLFormElement): boolean {
    return (pendingUploads.get(form) ?? 0) > 0;
}

// ── Feedback ─────────────────────────────────────────────────────────────────

// Edit pages have no notification toast, so each editor gets a live status region under it. The notifier of bloom isn't
// used: it would add its dependencies to the bundles of the editors, for no visible message.
/** Shows messages in a live status region, with the given class, inserted after an element (the editor). */
export const showStatusAfter = (
    box: Element | null | undefined,
    className: string,
    messages: string[],
    severity: SeverityLevel,
) => {
    if (!box?.parentElement) {
        return;
    }

    let status = box.nextElementSibling;
    if (!status?.classList.contains(className)) {
        status = document.createElement("div");
        status.className = `${className} hint`;
        status.setAttribute("role", "status");
        status.setAttribute("aria-live", "polite");
        box.insertAdjacentElement("afterend", status);
    }

    status.textContent = messages.join(" ");
    status.classList.toggle("text-danger", severity === SeverityLevel.Error || severity === SeverityLevel.Warn);
};

const showStatus = (editor: TrumbowygEditor, messages: string[], severity: SeverityLevel) =>
    showStatusAfter(editor.$box?.[0] ?? editor.$ed?.[0], "trumbowyg-paste-status", messages, severity);

// ── Insertion ────────────────────────────────────────────────────────────────

// Each image gets a marker at the caret, replaced when its upload completes, so that several pastes don't share
// Trumbowyg's saved range and the images keep their order.
const insertMarkers = (editor: TrumbowygEditor, count: number): HTMLElement[] => {
    const editable = editor.$ed[0] as HTMLElement;
    const doc = editor.doc ?? document;
    const selection = doc.getSelection();

    let range: Range;
    if (selection && selection.rangeCount > 0 && editable.contains(selection.getRangeAt(0).commonAncestorContainer)) {
        range = selection.getRangeAt(0);
        range.deleteContents();
    } else {
        range = doc.createRange();
        range.selectNodeContents(editable);
        range.collapse(false);
    }

    const markers: HTMLElement[] = [];

    for (let i = 0; i < count; i++) {
        const marker = doc.createElement("span");
        marker.setAttribute(MarkerAttribute, newId());
        marker.setAttribute("contenteditable", "false");
        marker.className = "trumbowyg-paste-pending";
        marker.title = localize("PasteUploading");
        marker.textContent = "…";
        range.insertNode(marker);
        range.setStartAfter(marker);
        range.collapse(true);
        markers.push(marker);
    }

    selection?.removeAllRanges();
    selection?.addRange(range);

    return markers;
};

const createContent = (editor: TrumbowygEditor, file: UploadedMediaFile, insert: PasteImageInsert): Node => {
    const doc = editor.doc ?? document;

    if (insert === "url") {
        const img = doc.createElement("img");
        img.src = file.url;
        img.alt = "";
        return img;
    }

    // As the Insert Media button of the editors.
    return doc.createTextNode(` [image]${file.filePath}[/image]`);
};

const triggerChange = (editor: TrumbowygEditor) => {
    editor.syncCode();

    if (editor.$c?.trigger) {
        editor.$c.trigger("tbwchange");
    } else {
        editor.$c?.[0]?.dispatchEvent(new Event("tbwchange", { bubbles: true }));
    }
};

// The markers are never saved, nor shown in the code view: they are removed from the HTML Trumbowyg writes to the
// textarea.
const stripMarkersOnSync = (editor: TrumbowygEditor) => {
    const syncTextarea = editor.syncTextarea;

    editor.syncTextarea = function () {
        syncTextarea.call(editor);

        const html = editor.$ta.val();
        if (html.includes(MarkerAttribute)) {
            const container = document.createElement("div");
            container.innerHTML = html;
            container.querySelectorAll(`[${MarkerAttribute}]`).forEach((marker) => marker.remove());
            editor.$ta.val(container.innerHTML);
        }
    };
};

/** Returns why a pasted image can't be uploaded (its type or size), or null. */
export const validateFile = (file: File): string | null => {
    if (!extensionsByType[file.type]) {
        return localize("PasteUnsupportedType", file.type || "?");
    }

    const maxFileSize = Number(getPickerConfigElement()?.dataset.maxFileSize ?? 0);
    if (maxFileSize > 0 && file.size > maxFileSize) {
        return localize("PasteTooLarge", formatSize(maxFileSize));
    }

    return null;
};

/** Gives a pasted image a unique name, as the images of the clipboard are usually all named "image.png". */
export const renamePastedFile = (file: File): File =>
    new File([file], `pasted-${newId()}.${extensionsByType[file.type]}`, { type: file.type });

const uploadPastedImages = async (
    editor: TrumbowygEditor,
    config: PasteImageConfig,
    files: File[],
    uploader: MediaPasteUploader,
) => {
    const status = (messages: string[], severity: SeverityLevel) => showStatus(editor, messages, severity);

    if (!uploader.isAvailable()) {
        status([localize("PasteUnavailable")], SeverityLevel.Error);
        return;
    }

    const editable = editor.$ed[0] as HTMLElement;
    const form = editor.$ta[0]?.closest("form") ?? null;
    const markers = insertMarkers(editor, files.length);
    const errors: string[] = [];
    let uploaded = 0;

    acquireForm(form, (message) => status([message], SeverityLevel.Warn));
    status([localize("PasteUploading")], SeverityLevel.Info);

    try {
        // One upload at a time, in the order of the images.
        for (let i = 0; i < files.length; i++) {
            const marker = markers[i];
            const invalid = validateFile(files[i]);

            if (invalid) {
                marker.remove();
                errors.push(invalid);
                continue;
            }

            const file = renamePastedFile(files[i]);

            try {
                const result = await uploader.upload(file, config.folder);

                if (marker.isConnected && editable.contains(marker)) {
                    marker.replaceWith(createContent(editor, result, config.insert));
                    uploaded++;
                } else {
                    // The marker was removed while uploading (undo, deleted, editor destroyed): the file is kept.
                    errors.push(localize("PasteNotInserted", result.filePath));
                }
            } catch (error) {
                marker.remove();
                errors.push(localize("PasteUploadFailed", error instanceof Error ? error.message : String(error)));
            }
        }
    } finally {
        markers.forEach((marker) => marker.remove());
        releaseForm(form);
        triggerChange(editor);
    }

    if (errors.length > 0) {
        status(errors, SeverityLevel.Error);
    } else if (uploaded > 0) {
        status([localize("PasteUploaded")], SeverityLevel.Success);
    }
};

const handlePaste = (editor: TrumbowygEditor, uploader: MediaPasteUploader, event: Event | { originalEvent?: Event }) => {
    const config = getPasteImageConfig(editor);
    if (config.mode === "Default") {
        return;
    }

    const pasteEvent = ((event as { originalEvent?: Event }).originalEvent ?? event) as ClipboardEvent;
    const files = getPastedImageFiles(pasteEvent.clipboardData);

    if (!files) {
        return;
    }

    pasteEvent.preventDefault();

    if (config.mode === "Disabled") {
        showStatus(editor, [localize("PasteIgnored")], SeverityLevel.Warn);
        return;
    }

    void uploadPastedImages(editor, config, files, uploader);
};

/**
 * Registers the Trumbowyg plugins handling the pasted images, once per page even when several bundles call it, and
 * before the editors are created.
 *
 * @returns false when Trumbowyg isn't loaded or the plugins were already registered.
 */
export default function registerTrumbowygMediaPaste(
    uploader: MediaPasteUploader,
    jq: TrumbowygJQuery | undefined = (window as unknown as { jQuery?: TrumbowygJQuery }).jQuery,
): boolean {
    const trumbowyg = jq?.trumbowyg;
    if (!trumbowyg || window.__orchardCoreTrumbowygMediaPaste) {
        return false;
    }

    window.__orchardCoreTrumbowygMediaPaste = true;

    const plugins = (trumbowyg.plugins ??= {});
    const isDefault = (editor: TrumbowygEditor) => getPasteImageConfig(editor).mode === "Default";

    // pasteImage inserts Base64 images: it only runs in the editors in "Default" mode. An existing shouldInit hook is
    // kept. When pasteImage isn't registered yet, Trumbowyg's plugin file merges its init into this entry later.
    const pasteImage = plugins.pasteImage;
    const previousShouldInit = pasteImage?.shouldInit;
    const shouldInitPasteImage = (editor: TrumbowygEditor) =>
        isDefault(editor) && (previousShouldInit ? previousShouldInit(editor) : true);

    if (pasteImage) {
        pasteImage.shouldInit = shouldInitPasteImage;
    } else {
        plugins.pasteImage = {
            shouldInit: shouldInitPasteImage,
            // Replaced by the init of pasteImage when it's loaded.
            init: () => undefined,
        };
    }

    plugins.mediaPasteImage = {
        shouldInit: (editor) => !isDefault(editor),
        init: (editor) => {
            stripMarkersOnSync(editor);
            editor.pasteHandlers.push((event) => handlePaste(editor, uploader, event));
        },
    };

    return true;
}
