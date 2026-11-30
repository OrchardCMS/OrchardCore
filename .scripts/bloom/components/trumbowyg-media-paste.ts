// Uploads the images pasted in the Trumbowyg editors (the "Trumbowyg" and "Wysiwyg" editors of the HTML part and field)
// to the Media library, or ignores them, as configured for each editor.
//
// The mode of an editor comes from the nearest [data-paste-image-mode] ancestor of its textarea, rendered by the Media
// wrapper of the editor. Without it the mode is "Default", and the editor keeps Trumbowyg's own behavior: the pasteImage
// plugin inserts the images as Base64 data. Trumbowyg's plugins are registered globally, so the decision is taken for
// each editor in the shouldInit hooks of the plugins.
//
// In "Media" and "Disabled" modes, a paste holding image files and no text is handled here. A paste that also holds
// text (e.g. a selection copied from Word) is left to the editor, without the Base64 images of pasteImage; the images
// its HTML carries as data: URLs are then uploaded (Media) or removed (Disabled) once the editor has inserted them.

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
    is?(selector: string): boolean;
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

    // A replacer function, so that "$" in an argument (a path, a server message) is not read as a pattern.
    return args.reduce((result, arg, index) => result.replace(`{${index}}`, () => arg), text);
};

const formatSize = (bytes: number): string => {
    let format: Intl.NumberFormat;
    try {
        format = new Intl.NumberFormat(document.documentElement.lang || undefined, { maximumFractionDigits: 1 });
    } catch {
        format = new Intl.NumberFormat(undefined, { maximumFractionDigits: 1 });
    }

    return bytes >= 1024 * 1024 ? `${format.format(bytes / (1024 * 1024))} MB` : `${format.format(bytes / 1024)} KB`;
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

interface PendingUploads {
    count: number;
    announce: (message: string) => void;
}

// The pending uploads of each editor of a form, and how the editor announces them.
const pendingUploads = new WeakMap<HTMLFormElement, Map<object, PendingUploads>>();

// While a form has pending uploads, its submit is cancelled, and each editor still uploading says so: a submit button,
// Enter in a field and requestSubmit() all raise the submit event. A direct form.submit() call raises no event and
// can't be blocked.
/**
 * Blocks the submit of a form while an editor uploads, until {@link releaseForm} is called for the editor.
 *
 * @param announce Tells the user, under the editor, why the form isn't submitted.
 */
export const acquireForm = (form: HTMLFormElement | null, editor: object, announce: (message: string) => void) => {
    if (!form) {
        return;
    }

    let editors = pendingUploads.get(form);

    if (!editors) {
        editors = new Map();
        pendingUploads.set(form, editors);

        form.addEventListener(
            "submit",
            (event) => {
                if (hasPendingPasteUploads(form)) {
                    event.preventDefault();
                    event.stopImmediatePropagation();
                    pendingUploads.get(form)?.forEach((pending) => {
                        if (pending.count > 0) {
                            pending.announce(localize("PasteInProgress"));
                        }
                    });
                }
            },
            true,
        );
    }

    editors.set(editor, { count: (editors.get(editor)?.count ?? 0) + 1, announce });
};

/** Ends an upload of an editor started with {@link acquireForm}. */
export const releaseForm = (form: HTMLFormElement | null, editor: object) => {
    const pending = form ? pendingUploads.get(form)?.get(editor) : undefined;
    if (pending) {
        pending.count = Math.max(0, pending.count - 1);
    }
};

/** Whether a form has pasted images still uploading. */
export function hasPendingPasteUploads(form: HTMLFormElement): boolean {
    return Array.from(pendingUploads.get(form)?.values() ?? []).some((pending) => pending.count > 0);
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

// Each image gets a marker, replaced when its upload completes, so that several pastes don't share Trumbowyg's saved
// range and the images keep their order. A marker is found again by its id: some paste plugins rewrite the HTML of the
// editor, which replaces its elements by copies.
const createMarker = (doc: Document): HTMLElement => {
    const marker = doc.createElement("span");
    marker.setAttribute(MarkerAttribute, newId());
    marker.setAttribute("contenteditable", "false");
    marker.className = "trumbowyg-paste-pending";
    marker.title = localize("PasteUploading");
    marker.textContent = "…";

    return marker;
};

const findMarker = (editable: HTMLElement, id: string) =>
    editable.querySelector<HTMLElement>(`[${MarkerAttribute}="${id}"]`);

// Inserts the markers of the pasted image files at the caret, in place of the selection as a paste does. Returns their
// ids, and the content they replace, put back when the images can't be inserted.
const insertMarkers = (editor: TrumbowygEditor, count: number): { ids: string[]; replaced: DocumentFragment | null } => {
    const editable = editor.$ed[0] as HTMLElement;
    const doc = editor.doc ?? document;
    const selection = doc.getSelection();

    let range: Range;
    let replaced: DocumentFragment | null = null;
    if (selection && selection.rangeCount > 0 && editable.contains(selection.getRangeAt(0).commonAncestorContainer)) {
        range = selection.getRangeAt(0);
        replaced = range.collapsed ? null : range.extractContents();
    } else {
        range = doc.createRange();
        range.selectNodeContents(editable);
        range.collapse(false);
    }

    const ids: string[] = [];

    for (let i = 0; i < count; i++) {
        const marker = createMarker(doc);
        range.insertNode(marker);
        range.setStartAfter(marker);
        range.collapse(true);
        ids.push(marker.getAttribute(MarkerAttribute) as string);
    }

    selection?.removeAllRanges();
    selection?.addRange(range);

    return { ids, replaced };
};

// ── Images carried by pasted HTML ───────────────────────────────────────────

const DataImageSelector = 'img[src^="data:image/" i]';

// Counts the data: images of the editor by source, to tell the ones a paste adds from the existing ones.
const countDataImages = (editable: HTMLElement): Map<string, number> => {
    const counts = new Map<string, number>();
    editable.querySelectorAll(DataImageSelector).forEach((img) => {
        const src = img.getAttribute("src") as string;
        counts.set(src, (counts.get(src) ?? 0) + 1);
    });

    return counts;
};

const takeNewDataImages = (editable: HTMLElement, before: Map<string, number>): HTMLImageElement[] => {
    const remaining = new Map(before);
    const added: HTMLImageElement[] = [];

    editable.querySelectorAll<HTMLImageElement>(DataImageSelector).forEach((img) => {
        const src = img.getAttribute("src") as string;
        const count = remaining.get(src) ?? 0;
        if (count > 0) {
            remaining.set(src, count - 1);
        } else {
            added.push(img);
        }
    });

    return added;
};

/** Returns the image file of a data: URL, or null when it isn't a Base64 image. */
export function dataUrlToFile(src: string): File | null {
    const match = /^data:(image\/[a-z0-9.+-]+);base64,([\s\S]*)$/i.exec(src.trim());
    if (!match) {
        return null;
    }

    try {
        const binary = atob(match[2].replace(/\s+/g, ""));
        const bytes = new Uint8Array(binary.length);
        for (let i = 0; i < binary.length; i++) {
            bytes[i] = binary.charCodeAt(i);
        }

        return new File([bytes], "image", { type: match[1].toLowerCase() });
    } catch {
        return null;
    }
}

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

// Whether the editor shows its HTML code, which the user may be editing in the textarea.
const isCodeView = (editor: TrumbowygEditor) =>
    editor.$box?.[0]?.classList.contains("trumbowyg-editor-hidden") ?? false;

const triggerChange = (editor: TrumbowygEditor) => {
    // syncCode() reloads an editor that isn't visible (a collapsed widget, another tab) from its textarea, which would
    // drop the inserted images: the editor is written to the textarea instead. In code view the textarea is left as the
    // user edits it.
    if (!isCodeView(editor)) {
        if (editor.$ed.is?.(":visible")) {
            editor.syncCode();
        } else {
            editor.syncTextarea();
        }
    }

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

interface PastedImage {
    /** The image, or null when it couldn't be read. */
    file: File | null;
    /** The id of the marker the image replaces. */
    markerId: string;
}

// Uploads the images one at a time, in order, and replaces their markers. The content the paste replaced, if any, is put
// back in place of the first image that can't be inserted, so that a failed paste doesn't lose the selected content.
const uploadPastedImages = async (
    editor: TrumbowygEditor,
    config: PasteImageConfig,
    images: PastedImage[],
    uploader: MediaPasteUploader,
    replaced: DocumentFragment | null = null,
) => {
    const status = (messages: string[], severity: SeverityLevel) => showStatus(editor, messages, severity);
    const editable = editor.$ed[0] as HTMLElement;
    const form = editor.$ta[0]?.closest("form") ?? null;
    const errors: string[] = [];
    let uploaded = 0;

    const dropMarker = (markerId: string) => {
        const marker = findMarker(editable, markerId);
        if (marker && replaced) {
            marker.replaceWith(replaced);
            replaced = null;
        } else {
            marker?.remove();
        }
    };

    acquireForm(form, editor, (message) => status([message], SeverityLevel.Warn));
    status([localize("PasteUploading")], SeverityLevel.Info);

    try {
        for (const image of images) {
            const invalid = image.file ? validateFile(image.file) : localize("PasteUnsupportedType", "?");

            if (invalid || !image.file) {
                dropMarker(image.markerId);
                errors.push(invalid as string);
                continue;
            }

            const file = renamePastedFile(image.file);

            try {
                const result = await uploader.upload(file, config.folder);
                const marker = findMarker(editable, image.markerId);

                if (marker && !isCodeView(editor)) {
                    marker.replaceWith(createContent(editor, result, config.insert));
                    uploaded++;
                } else {
                    // The marker was removed while uploading (undo, deleted, editor destroyed), or the editor shows
                    // its code, which the user may be editing: the file is kept.
                    marker?.remove();
                    errors.push(localize("PasteNotInserted", result.filePath));
                }
            } catch (error) {
                dropMarker(image.markerId);
                errors.push(localize("PasteUploadFailed", error instanceof Error ? error.message : String(error)));
            }
        }
    } finally {
        images.forEach((image) => findMarker(editable, image.markerId)?.remove());
        releaseForm(form, editor);
        triggerChange(editor);
    }

    if (errors.length > 0) {
        status(errors, SeverityLevel.Error);
    } else if (uploaded > 0) {
        status([localize("PasteUploaded")], SeverityLevel.Success);
    }
};

// A paste holding text is inserted by the editor and its paste plugins, in timeouts queued during the paste event.
// The data: images it added are looked for once they all ran, then uploaded in place, or removed.
const handlePastedDataImages = (
    editor: TrumbowygEditor,
    config: PasteImageConfig,
    before: Map<string, number>,
    uploader: MediaPasteUploader,
) => {
    const editable = editor.$ed[0] as HTMLElement;
    const added = takeNewDataImages(editable, before);

    if (added.length === 0) {
        return;
    }

    if (config.mode === "Disabled" || !uploader.isAvailable()) {
        added.forEach((img) => img.remove());
        triggerChange(editor);
        showStatus(
            editor,
            [localize(config.mode === "Disabled" ? "PasteIgnored" : "PasteUnavailable")],
            config.mode === "Disabled" ? SeverityLevel.Warn : SeverityLevel.Error,
        );
        return;
    }

    const doc = editor.doc ?? document;
    const images = added.map((img): PastedImage => {
        const file = dataUrlToFile(img.getAttribute("src") as string);
        const marker = createMarker(doc);
        img.replaceWith(marker);

        return { file, markerId: marker.getAttribute(MarkerAttribute) as string };
    });

    void uploadPastedImages(editor, config, images, uploader);
};

const handlePaste = (editor: TrumbowygEditor, uploader: MediaPasteUploader, event: Event | { originalEvent?: Event }) => {
    const config = getPasteImageConfig(editor);
    if (config.mode === "Default") {
        return;
    }

    const pasteEvent = ((event as { originalEvent?: Event }).originalEvent ?? event) as ClipboardEvent;
    const files = getPastedImageFiles(pasteEvent.clipboardData);

    if (!files) {
        // Trumbowyg queues its own timeout after the paste handlers, so the scan waits for a second one.
        const before = countDataImages(editor.$ed[0] as HTMLElement);
        setTimeout(() => setTimeout(() => handlePastedDataImages(editor, config, before, uploader), 0), 0);
        return;
    }

    pasteEvent.preventDefault();

    if (config.mode === "Disabled") {
        showStatus(editor, [localize("PasteIgnored")], SeverityLevel.Warn);
        return;
    }

    if (!uploader.isAvailable()) {
        showStatus(editor, [localize("PasteUnavailable")], SeverityLevel.Error);
        return;
    }

    const { ids, replaced } = insertMarkers(editor, files.length);
    const images = ids.map((markerId, i): PastedImage => ({ file: files[i], markerId }));

    void uploadPastedImages(editor, config, images, uploader, replaced);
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
