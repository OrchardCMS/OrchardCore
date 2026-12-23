import { readFileSync } from "node:fs";
import path from "node:path";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import registerTrumbowygMediaPaste, {
    dataUrlToFile,
    getPastedImageFiles,
    hasPendingPasteUploads,
    type MediaPasteUploader,
    type UploadedMediaFile,
} from "../trumbowyg-media-paste";

// The specs run the jQuery and Trumbowyg files that OrchardCore.Resources ships, so bloom doesn't depend on them.
// They are evaluated again for each test, so that every test starts with a fresh $.trumbowyg and can choose the load
// order of the plugins.
const resources = path.resolve(import.meta.dirname, "../../../../src/OrchardCore.Modules/OrchardCore.Resources");
const readResource = (file: string) => readFileSync(path.join(resources, file), "utf8");
const sources = {
    jquery: readResource("wwwroot/Scripts/jquery.js"),
    trumbowyg: readResource("wwwroot/Scripts/trumbowyg/trumbowyg.js"),
    pasteImage: readResource("Assets/trumbowyg/plugins/pasteimage/trumbowyg.pasteimage.js"),
};

// eslint-disable-next-line @typescript-eslint/no-explicit-any
type Any = any;

const evaluate = (source: string) => window.eval(source);

const loadTrumbowyg = (options: { register?: "beforePasteImage" | "afterPasteImage" | "never"; uploader?: MediaPasteUploader } = {}) => {
    evaluate(sources.jquery);
    const $ = (window as Any).jQuery;

    // jsdom has no layout: Trumbowyg syncs the textarea from the editor only when the editor is visible.
    $.expr.pseudos.visible = () => true;

    evaluate(sources.trumbowyg);
    $.trumbowyg.svgPath = false;

    const register = options.register ?? "afterPasteImage";
    const uploader = options.uploader ?? createUploader().uploader;

    if (register === "beforePasteImage") {
        registerTrumbowygMediaPaste(uploader);
    }

    evaluate(sources.pasteImage);

    if (register === "afterPasteImage") {
        registerTrumbowygMediaPaste(uploader);
    }

    return $;
};

type Deferred = { resolve: (file: UploadedMediaFile) => void; reject: (error: Error) => void };

const createUploader = (options: { available?: boolean; manual?: boolean } = {}) => {
    const pending: Deferred[] = [];
    const upload = vi.fn<MediaPasteUploader["upload"]>((file, folder) => {
        if (options.manual) {
            return new Promise((resolve, reject) => pending.push({ resolve, reject }));
        }

        return Promise.resolve({ filePath: `${folder}/${file.name}`, url: `/media/${folder}/${file.name}?v=1`, name: file.name });
    });

    const uploader: MediaPasteUploader = {
        isAvailable: () => options.available ?? true,
        upload,
    };

    return { uploader, upload, pending };
};

const createEditor = ($: Any, attributes: Record<string, string> = {}, html = "<p>Hello</p>") => {
    const form = document.createElement("form");
    const host = document.createElement("div");
    Object.entries(attributes).forEach(([name, value]) => host.setAttribute(name, value));
    const textarea = document.createElement("textarea");
    textarea.value = html;
    host.appendChild(textarea);
    form.appendChild(host);
    document.body.appendChild(form);

    $(textarea).trumbowyg({ svgPath: false });
    const editor = $(textarea).data("trumbowyg");

    return { form, host, textarea, editor, editable: editor.$ed[0] as HTMLElement };
};

const mediaAttributes = (insert = "shortcode") => ({
    "data-paste-image-mode": "Media",
    "data-paste-image-folder": "upload/pasted",
    "data-paste-image-insert": insert,
});

const imageFile = (type = "image/png", size = 3) => new File(["x".repeat(size)], "image.png", { type });

const createClipboard = (options: { text?: string; files?: File[] }): DataTransfer => {
    const files = options.files ?? [];

    return {
        getData: (type: string) => (type === "text/plain" ? options.text ?? "" : ""),
        items: files.map((file) => ({ kind: "file", type: file.type, getAsFile: () => file })),
        files,
    } as unknown as DataTransfer;
};

const placeCaretAtEnd = (editable: HTMLElement) => {
    const paragraph = editable.querySelector("p") ?? editable;
    const range = document.createRange();
    range.selectNodeContents(paragraph);
    range.collapse(false);
    const selection = document.getSelection()!;
    selection.removeAllRanges();
    selection.addRange(range);
};

const paste = (editable: HTMLElement, clipboard: DataTransfer) => {
    placeCaretAtEnd(editable);
    const event = new Event("paste", { bubbles: true, cancelable: true });
    Object.defineProperty(event, "clipboardData", { value: clipboard });
    editable.dispatchEvent(event);
    return event;
};

const flush = async () => {
    for (let i = 0; i < 5; i++) {
        await Promise.resolve();
    }
};

const loadedPluginNames = ($: Any, editor: Any) =>
    Object.entries($.trumbowyg.plugins)
        .filter(([, plugin]) => editor.loadedPlugins.includes(plugin))
        .map(([name]) => name);

const statusText = (host: HTMLElement) => host.querySelector(".trumbowyg-paste-status")?.textContent ?? "";

beforeEach(() => {
    delete window.__orchardCoreTrumbowygMediaPaste;
    delete (window as Any).jQuery;
    delete (window as Any).$;
    document.body.innerHTML = "";
});

afterEach(() => {
    vi.useRealTimers();
});

describe("getPastedImageFiles", () => {
    it("returns the image files of a paste holding only images, in order", () => {
        const first = imageFile("image/png");
        const second = imageFile("image/jpeg");

        expect(getPastedImageFiles(createClipboard({ files: [first, second] }))).toEqual([first, second]);
    });

    it("treats whitespace text as no text", () => {
        expect(getPastedImageFiles(createClipboard({ text: " \n ", files: [imageFile()] }))).toHaveLength(1);
    });

    it.each([
        ["text and an image", { text: "Hello", files: [imageFile()] }],
        ["text only", { text: "Hello" }],
        ["no image file", { files: [new File(["x"], "a.txt", { type: "text/plain" })] }],
    ])("leaves %s to the editor", (_, clipboard) => {
        expect(getPastedImageFiles(createClipboard(clipboard))).toBeNull();
    });

    it("leaves a paste without clipboard data to the editor", () => {
        expect(getPastedImageFiles(null)).toBeNull();
    });
});

describe("registerTrumbowygMediaPaste", () => {
    it.each(["afterPasteImage", "beforePasteImage"] as const)(
        "runs pasteImage only in the editors in Default mode when registered %s",
        (register) => {
            const $ = loadTrumbowyg({ register });

            const media = createEditor($, mediaAttributes());
            const disabled = createEditor($, { "data-paste-image-mode": "Disabled" });
            const defaultEditor = createEditor($);

            expect(loadedPluginNames($, media.editor)).toContain("mediaPasteImage");
            expect(loadedPluginNames($, media.editor)).not.toContain("pasteImage");
            expect(loadedPluginNames($, disabled.editor)).toContain("mediaPasteImage");
            expect(loadedPluginNames($, disabled.editor)).not.toContain("pasteImage");
            expect(loadedPluginNames($, defaultEditor.editor)).toContain("pasteImage");
            expect(loadedPluginNames($, defaultEditor.editor)).not.toContain("mediaPasteImage");

            // The real pasteImage handler is added to the editor in Default mode, whatever the load order.
            expect(defaultEditor.editor.pasteHandlers).toHaveLength(1);
            expect(media.editor.pasteHandlers).toHaveLength(1);
        },
    );

    it("keeps an existing shouldInit hook of pasteImage", () => {
        evaluate(sources.jquery);
        const $ = (window as Any).jQuery;
        $.expr.pseudos.visible = () => true;
        evaluate(sources.trumbowyg);
        evaluate(sources.pasteImage);
        $.trumbowyg.plugins.pasteImage.shouldInit = () => false;

        registerTrumbowygMediaPaste(createUploader().uploader);

        expect(loadedPluginNames($, createEditor($).editor)).not.toContain("pasteImage");
    });

    it("registers once per page", () => {
        loadTrumbowyg();

        expect(registerTrumbowygMediaPaste(createUploader().uploader)).toBe(false);
    });

    it("does nothing without Trumbowyg", () => {
        expect(registerTrumbowygMediaPaste(createUploader().uploader, undefined)).toBe(false);
        expect(window.__orchardCoreTrumbowygMediaPaste).toBeUndefined();
    });
});

describe("pasting images", () => {
    it("uploads a pasted image to the folder and inserts its shortcode", async () => {
        const { uploader, upload } = createUploader();
        const $ = loadTrumbowyg({ uploader });
        const { editable, textarea } = createEditor($, mediaAttributes());

        const event = paste(editable, createClipboard({ files: [imageFile()] }));
        await flush();

        expect(event.defaultPrevented).toBe(true);
        expect(upload).toHaveBeenCalledTimes(1);
        const [file, folder] = upload.mock.calls[0];
        expect(folder).toBe("upload/pasted");
        expect(file.name).toMatch(/^pasted-[0-9a-f-]+\.png$/);
        expect(file.type).toBe("image/png");
        expect(editable.innerHTML).toContain(`[image]upload/pasted/${file.name}[/image]`);
        expect(textarea.value).toContain(`[image]upload/pasted/${file.name}[/image]`);
        expect(textarea.value).not.toContain("data-oc-paste");
    });

    it("inserts an img with the URL when the editor inserts media with URLs", async () => {
        const { uploader, upload } = createUploader();
        const $ = loadTrumbowyg({ uploader });
        const { editable } = createEditor($, mediaAttributes("url"));

        paste(editable, createClipboard({ files: [imageFile("image/jpeg")] }));
        await flush();

        const file = upload.mock.calls[0][0];
        expect(file.name).toMatch(/\.jpg$/);
        const img = editable.querySelector("img");
        expect(img?.getAttribute("src")).toBe(`/media/upload/pasted/${file.name}?v=1`);
    });

    it("inserts the images of one paste in order", async () => {
        const { uploader, upload } = createUploader();
        const $ = loadTrumbowyg({ uploader });
        const { editable } = createEditor($, mediaAttributes());

        paste(editable, createClipboard({ files: [imageFile("image/png"), imageFile("image/gif")] }));
        await flush();

        const names = upload.mock.calls.map(([file]) => file.name);
        const html = editable.innerHTML;
        expect(html.indexOf(names[0])).toBeGreaterThan(-1);
        expect(html.indexOf(names[0])).toBeLessThan(html.indexOf(names[1]));
    });

    it("leaves a paste holding text to the editor, without uploading", async () => {
        const { uploader, upload } = createUploader();
        const $ = loadTrumbowyg({ uploader });
        const { editable } = createEditor($, mediaAttributes());

        const event = paste(editable, createClipboard({ text: "Hello", files: [imageFile()] }));
        await flush();

        expect(event.defaultPrevented).toBe(false);
        expect(upload).not.toHaveBeenCalled();
    });

    it("ignores the pasted images in Disabled mode", async () => {
        const { uploader, upload } = createUploader();
        const $ = loadTrumbowyg({ uploader });
        const { editable, host } = createEditor($, { "data-paste-image-mode": "Disabled" });

        const event = paste(editable, createClipboard({ files: [imageFile()] }));
        await flush();

        expect(event.defaultPrevented).toBe(true);
        expect(upload).not.toHaveBeenCalled();
        expect(editable.querySelector("img")).toBeNull();
        expect(statusText(host)).toBe("Pasted images are ignored in this editor.");
    });

    it("only handles the pastes of the editors in Media mode", async () => {
        const { uploader, upload } = createUploader();
        const $ = loadTrumbowyg({ uploader });
        const media = createEditor($, mediaAttributes());
        const defaultEditor = createEditor($);

        const event = paste(defaultEditor.editable, createClipboard({ text: "Hello" }));
        await flush();

        expect(event.defaultPrevented).toBe(false);
        expect(upload).not.toHaveBeenCalled();
        expect(media.editable.innerHTML).toBe("<p>Hello</p>");
    });

    it("inserts the images uploaded and reports the others", async () => {
        const { uploader, upload, pending } = createUploader({ manual: true });
        const $ = loadTrumbowyg({ uploader });
        const { editable, host } = createEditor($, mediaAttributes());

        paste(editable, createClipboard({ files: [imageFile("image/png"), imageFile("image/webp")] }));
        await flush();

        pending[0].reject(new Error("A file with this name already exists in the current folder."));
        await flush();
        const second = upload.mock.calls[1][0];
        pending[1].resolve({ filePath: `upload/pasted/${second.name}`, url: "/media/x" });
        await flush();

        expect(editable.innerHTML).toContain(`[image]upload/pasted/${second.name}[/image]`);
        expect(editable.querySelectorAll("[data-oc-paste]")).toHaveLength(0);
        expect(statusText(host)).toBe(
            "The pasted image could not be uploaded: A file with this name already exists in the current folder.",
        );
    });

    it("shows the progress of an upload in the title of its marker", async () => {
        const { uploader, upload } = createUploader({ manual: true });
        const $ = loadTrumbowyg({ uploader });
        const { editable } = createEditor($, mediaAttributes());

        paste(editable, createClipboard({ files: [imageFile()] }));
        await flush();
        upload.mock.calls[0][2]!.onProgress!(50, 200);

        expect(editable.querySelector<HTMLElement>("[data-oc-paste]")!.title).toBe("Uploading the pasted image... 25%");
    });

    it("rejects the image types that can't be uploaded", async () => {
        const { uploader, upload } = createUploader();
        const $ = loadTrumbowyg({ uploader });
        const { editable, host } = createEditor($, mediaAttributes());

        paste(editable, createClipboard({ files: [imageFile("image/tiff")] }));
        await flush();

        expect(upload).not.toHaveBeenCalled();
        expect(statusText(host)).toBe("This type of image can't be pasted: image/tiff");
    });

    it("rejects the images larger than the maximum upload size", async () => {
        const config = document.createElement("div");
        config.setAttribute("data-media-picker-config", "");
        config.dataset.maxFileSize = "2048";
        const { uploader, upload } = createUploader();
        const $ = loadTrumbowyg({ uploader });
        const { editable, host } = createEditor($, mediaAttributes());
        document.body.appendChild(config);

        paste(editable, createClipboard({ files: [imageFile("image/png", 4096)] }));
        await flush();

        expect(upload).not.toHaveBeenCalled();
        expect(statusText(host)).toBe("The pasted image exceeds the maximum upload size of 2 KB.");
    });

    it("uses the localized strings of the picker config element", async () => {
        const config = document.createElement("div");
        config.setAttribute("data-media-picker-config", "");
        config.dataset.translations = JSON.stringify({ PasteIgnored: "Ignorées" });
        document.body.appendChild(config);
        const $ = loadTrumbowyg();
        const { editable, host } = createEditor($, { "data-paste-image-mode": "Disabled" });

        paste(editable, createClipboard({ files: [imageFile()] }));
        await flush();

        expect(statusText(host)).toBe("Ignorées");
    });

    it("reports an unavailable media library and inserts nothing", async () => {
        const { uploader, upload } = createUploader({ available: false });
        const $ = loadTrumbowyg({ uploader });
        const { editable, host } = createEditor($, mediaAttributes());

        const event = paste(editable, createClipboard({ files: [imageFile()] }));
        await flush();

        expect(event.defaultPrevented).toBe(true);
        expect(upload).not.toHaveBeenCalled();
        expect(editable.querySelectorAll("[data-oc-paste]")).toHaveLength(0);
        expect(statusText(host)).toBe("The media library is not available, so the pasted image can't be uploaded.");
    });

    it("blocks the submit of the form while uploading, and keeps the markers out of the textarea", async () => {
        const { uploader, upload, pending } = createUploader({ manual: true });
        const $ = loadTrumbowyg({ uploader });
        const { editable, textarea, form, editor } = createEditor($, mediaAttributes());
        const submitted = vi.fn();
        form.addEventListener("submit", (event) => {
            submitted();
            event.preventDefault();
        });

        paste(editable, createClipboard({ files: [imageFile()] }));
        await flush();

        expect(editable.querySelectorAll("[data-oc-paste]")).toHaveLength(1);
        editor.syncCode();
        expect(textarea.value).not.toContain("data-oc-paste");
        expect(hasPendingPasteUploads(form)).toBe(true);

        const blocked = new Event("submit", { bubbles: true, cancelable: true });
        form.dispatchEvent(blocked);
        expect(blocked.defaultPrevented).toBe(true);
        expect(submitted).not.toHaveBeenCalled();

        const file = upload.mock.calls[0][0];
        pending[0].resolve({ filePath: `upload/pasted/${file.name}`, url: "/media/x" });
        await flush();

        expect(hasPendingPasteUploads(form)).toBe(false);
        form.dispatchEvent(new Event("submit", { bubbles: true, cancelable: true }));
        expect(submitted).toHaveBeenCalledTimes(1);
    });

    it("releases the form when an upload fails", async () => {
        const { uploader, pending } = createUploader({ manual: true });
        const $ = loadTrumbowyg({ uploader });
        const { editable, form } = createEditor($, mediaAttributes());

        paste(editable, createClipboard({ files: [imageFile()] }));
        await flush();
        pending[0].reject(new Error("Upload failed: 500"));
        await flush();

        expect(hasPendingPasteUploads(form)).toBe(false);
    });

    it("reports an image uploaded after its marker was removed", async () => {
        const { uploader, upload, pending } = createUploader({ manual: true });
        const $ = loadTrumbowyg({ uploader });
        const { editable, host } = createEditor($, mediaAttributes());

        paste(editable, createClipboard({ files: [imageFile()] }));
        await flush();
        editable.querySelector("[data-oc-paste]")!.remove();

        const file = upload.mock.calls[0][0];
        pending[0].resolve({ filePath: `upload/pasted/${file.name}`, url: "/media/x" });
        await flush();

        expect(editable.innerHTML).not.toContain("[image]");
        expect(statusText(host)).toBe(`The pasted image was uploaded to upload/pasted/${file.name} but could not be inserted.`);
    });

    it("keeps the pastes of two editors apart", async () => {
        const { uploader, upload } = createUploader();
        const $ = loadTrumbowyg({ uploader });
        const first = createEditor($, mediaAttributes());
        const second = createEditor($, { ...mediaAttributes("url"), "data-paste-image-folder": "images" });

        paste(second.editable, createClipboard({ files: [imageFile()] }));
        await flush();

        expect(upload.mock.calls[0][1]).toBe("images");
        expect(second.editable.querySelector("img")).not.toBeNull();
        expect(first.editable.innerHTML).toBe("<p>Hello</p>");
    });
});

// A 1x1 PNG.
const PngDataUrl =
    "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";

// The browser inserts the HTML of a paste holding text itself, after the paste handlers ran.
const pasteHtml = (editable: HTMLElement, text: string, html: string) => {
    const event = paste(editable, createClipboard({ text }));
    editable.insertAdjacentHTML("beforeend", html);
    return event;
};

// Waits for the timeouts queued by the paste and by the handlers of these timeouts, each one queued after them.
const waitForTimeouts = async () => {
    for (let i = 0; i < 5; i++) {
        await new Promise((resolve) => setTimeout(resolve, 0));
    }
};

describe("dataUrlToFile", () => {
    it("reads the image of a Base64 data: URL", async () => {
        const file = dataUrlToFile(PngDataUrl);

        expect(file?.type).toBe("image/png");
        expect(new Uint8Array(await file!.arrayBuffer()).slice(1, 4)).toEqual(new Uint8Array([0x50, 0x4e, 0x47]));
    });

    it("ignores the whitespace of the Base64 data", () => {
        expect(dataUrlToFile(PngDataUrl.replace("base64,", "base64,\n  "))?.size).toBe(dataUrlToFile(PngDataUrl)?.size);
    });

    it.each([
        "data:text/plain;base64,SGVsbG8=",
        "data:image/svg+xml,<svg/>",
        "https://example.com/image.png",
        "data:image/png;base64,***",
    ])("returns null for %s", (src) => {
        expect(dataUrlToFile(src)).toBeNull();
    });
});

describe("pasting HTML with images", () => {
    it("uploads the data: images of a paste holding text and keeps the text", async () => {
        const { uploader, upload } = createUploader();
        const $ = loadTrumbowyg({ uploader });
        const { editable, textarea, host } = createEditor($, mediaAttributes());

        pasteHtml(editable, "Word text", `<p>Word text<img width="10" src="${PngDataUrl}"></p>`);
        await waitForTimeouts();
        await flush();

        expect(upload).toHaveBeenCalledTimes(1);
        const [file, folder] = upload.mock.calls[0];
        expect(folder).toBe("upload/pasted");
        expect(file.type).toBe("image/png");
        expect(file.name).toMatch(/^pasted-[0-9a-f-]+\.png$/);
        expect(editable.innerHTML).toContain("Word text");
        expect(editable.innerHTML).toContain(`[image]upload/pasted/${file.name}[/image]`);
        expect(editable.querySelector("img")).toBeNull();
        expect(textarea.value).not.toContain("data:image");
        expect(statusText(host)).toBe("The pasted image was uploaded to the media library.");
    });

    it("leaves the data: images that were in the editor before the paste", async () => {
        const { uploader, upload } = createUploader();
        const $ = loadTrumbowyg({ uploader });
        const { editable } = createEditor($, mediaAttributes(), `<p>Old<img src="${PngDataUrl}"></p>`);

        pasteHtml(editable, "New", `<p>New<img src="${PngDataUrl}"></p>`);
        await waitForTimeouts();
        await flush();

        expect(upload).toHaveBeenCalledTimes(1);
        expect(editable.querySelectorAll("img")).toHaveLength(1);
        expect(editable.innerHTML).toContain("[image]");
    });

    it("removes the data: images of a paste holding text in Disabled mode", async () => {
        const { uploader, upload } = createUploader();
        const $ = loadTrumbowyg({ uploader });
        const { editable, host } = createEditor($, { "data-paste-image-mode": "Disabled" });

        pasteHtml(editable, "Word text", `<p>Word text<img src="${PngDataUrl}"></p>`);
        await waitForTimeouts();

        expect(upload).not.toHaveBeenCalled();
        expect(editable.querySelector("img")).toBeNull();
        expect(editable.innerHTML).toContain("Word text");
        expect(statusText(host)).toBe("Pasted images are ignored in this editor.");
    });

    it("removes the data: images and reports an unavailable media library", async () => {
        const { uploader, upload } = createUploader({ available: false });
        const $ = loadTrumbowyg({ uploader });
        const { editable, host } = createEditor($, mediaAttributes());

        pasteHtml(editable, "Word text", `<p>Word text<img src="${PngDataUrl}"></p>`);
        await waitForTimeouts();

        expect(upload).not.toHaveBeenCalled();
        expect(editable.querySelector("img")).toBeNull();
        expect(statusText(host)).toBe("The media library is not available, so the pasted image can't be uploaded.");
    });

    it("leaves a paste holding text and linked images to the editor", async () => {
        const { uploader, upload } = createUploader();
        const $ = loadTrumbowyg({ uploader });
        const { editable } = createEditor($, mediaAttributes());

        pasteHtml(editable, "Article", `<p>Article<img src="https://example.com/photo.jpg"></p>`);
        await waitForTimeouts();

        expect(upload).not.toHaveBeenCalled();
        expect(editable.querySelector("img")?.getAttribute("src")).toBe("https://example.com/photo.jpg");
    });

    it("leaves the pastes of the editors in Default mode to Trumbowyg", async () => {
        const { uploader, upload } = createUploader();
        const $ = loadTrumbowyg({ uploader });
        const { editable } = createEditor($);

        pasteHtml(editable, "Word text", `<p>Word text<img src="${PngDataUrl}"></p>`);
        await waitForTimeouts();

        expect(upload).not.toHaveBeenCalled();
        expect(editable.querySelector("img")?.getAttribute("src")).toBe(PngDataUrl);
    });

    it("inserts an image whose marker was copied by a rewrite of the editor HTML", async () => {
        const { uploader, upload, pending } = createUploader({ manual: true });
        const $ = loadTrumbowyg({ uploader });
        const { editable } = createEditor($, mediaAttributes());

        paste(editable, createClipboard({ files: [imageFile()] }));
        await flush();

        // As the allowTagsFromPaste plugin does after a paste.
        const html = editable.innerHTML;
        editable.innerHTML = html;

        const file = upload.mock.calls[0][0];
        pending[0].resolve({ filePath: `upload/pasted/${file.name}`, url: "/media/x" });
        await flush();

        expect(editable.innerHTML).toContain(`[image]upload/pasted/${file.name}[/image]`);
        expect(editable.querySelectorAll("[data-oc-paste]")).toHaveLength(0);
    });
});

describe("review fixes", () => {
    it("writes an editor that isn't visible to its textarea instead of reloading it", async () => {
        const { uploader, upload, pending } = createUploader({ manual: true });
        const $ = loadTrumbowyg({ uploader });
        const { editable, textarea } = createEditor($, mediaAttributes());

        paste(editable, createClipboard({ files: [imageFile()] }));
        await flush();

        // The widget of the editor is collapsed while the image uploads.
        $.expr.pseudos.visible = () => false;
        const file = upload.mock.calls[0][0];
        pending[0].resolve({ filePath: `upload/pasted/${file.name}`, url: "/media/x" });
        await flush();

        expect(editable.innerHTML).toContain(`[image]upload/pasted/${file.name}[/image]`);
        expect(textarea.value).toContain(`[image]upload/pasted/${file.name}[/image]`);
    });

    it("reports an image uploaded while the editor shows its code, and leaves the code", async () => {
        const { uploader, upload, pending } = createUploader({ manual: true });
        const $ = loadTrumbowyg({ uploader });
        const { editable, textarea, editor, host } = createEditor($, mediaAttributes());

        paste(editable, createClipboard({ files: [imageFile()] }));
        await flush();

        editor.$box[0].classList.replace("trumbowyg-editor-visible", "trumbowyg-editor-hidden");
        textarea.value = "<p>Edited in the code view</p>";
        const file = upload.mock.calls[0][0];
        pending[0].resolve({ filePath: `upload/pasted/${file.name}`, url: "/media/x" });
        await flush();

        expect(textarea.value).toBe("<p>Edited in the code view</p>");
        expect(editable.querySelectorAll("[data-oc-paste]")).toHaveLength(0);
        expect(statusText(host)).toBe(`The pasted image was uploaded to upload/pasted/${file.name} but could not be inserted.`);
    });

    it("keeps the $ of the arguments of the messages", async () => {
        const { uploader, pending } = createUploader({ manual: true });
        const $ = loadTrumbowyg({ uploader });
        const { editable, host } = createEditor($, mediaAttributes());

        paste(editable, createClipboard({ files: [imageFile()] }));
        await flush();
        editable.querySelector("[data-oc-paste]")!.remove();
        pending[0].resolve({ filePath: "upload/a$&b$1/x.png", url: "/media/x" });
        await flush();

        expect(statusText(host)).toBe("The pasted image was uploaded to upload/a$&b$1/x.png but could not be inserted.");
    });

    it("says under each editor still uploading that the form can't be saved yet", async () => {
        const { uploader } = createUploader({ manual: true });
        const $ = loadTrumbowyg({ uploader });
        const form = document.createElement("form");
        document.body.appendChild(form);
        const first = createEditor($, mediaAttributes());
        const second = createEditor($, mediaAttributes());
        form.appendChild(first.host);
        form.appendChild(second.host);
        const idle = createEditor($, mediaAttributes());
        form.appendChild(idle.host);

        paste(first.editable, createClipboard({ files: [imageFile()] }));
        paste(second.editable, createClipboard({ files: [imageFile()] }));
        await flush();

        form.dispatchEvent(new Event("submit", { bubbles: true, cancelable: true }));

        expect(statusText(first.host)).toBe("Wait for the pasted images to be uploaded before saving.");
        expect(statusText(second.host)).toBe("Wait for the pasted images to be uploaded before saving.");
        expect(statusText(idle.host)).toBe("");
    });
});

describe("selection and clipboard variants", () => {
    // Pastes in place of the text of the first paragraph, as when the user selected it.
    const pasteOverSelection = (editable: HTMLElement, clipboard: DataTransfer) => {
        const paragraph = editable.querySelector("p")!;
        const range = document.createRange();
        range.selectNodeContents(paragraph);
        const selection = document.getSelection()!;
        selection.removeAllRanges();
        selection.addRange(range);
        const event = new Event("paste", { bubbles: true, cancelable: true });
        Object.defineProperty(event, "clipboardData", { value: clipboard });
        editable.dispatchEvent(event);
        return event;
    };

    it("puts the selected content back when the pasted image can't be uploaded", async () => {
        const { uploader, pending } = createUploader({ manual: true });
        const $ = loadTrumbowyg({ uploader });
        const { editable } = createEditor($, mediaAttributes(), "<p>Selected text</p>");

        pasteOverSelection(editable, createClipboard({ files: [imageFile()] }));
        await flush();
        expect(editable.textContent).not.toContain("Selected text");

        pending[0].reject(new Error("Upload failed: 500"));
        await flush();

        expect(editable.textContent).toContain("Selected text");
        expect(editable.querySelectorAll("[data-oc-paste]")).toHaveLength(0);
    });

    it("puts the selected content back when the pasted image is rejected", async () => {
        const { uploader, upload } = createUploader();
        const $ = loadTrumbowyg({ uploader });
        const { editable } = createEditor($, mediaAttributes(), "<p>Selected text</p>");

        pasteOverSelection(editable, createClipboard({ files: [imageFile("image/tiff")] }));
        await flush();

        expect(upload).not.toHaveBeenCalled();
        expect(editable.textContent).toContain("Selected text");
    });

    it("replaces the selected content with the uploaded image", async () => {
        const { uploader, upload } = createUploader();
        const $ = loadTrumbowyg({ uploader });
        const { editable } = createEditor($, mediaAttributes(), "<p>Selected text</p>");

        pasteOverSelection(editable, createClipboard({ files: [imageFile()] }));
        await flush();

        const file = upload.mock.calls[0][0];
        expect(editable.textContent).not.toContain("Selected text");
        expect(editable.innerHTML).toContain(`[image]upload/pasted/${file.name}[/image]`);
    });

    it("uploads the image of a browser's Copy image, which holds HTML and the file but no text", async () => {
        const { uploader, upload } = createUploader();
        const $ = loadTrumbowyg({ uploader });
        const { editable } = createEditor($, mediaAttributes());
        const file = imageFile();
        const clipboard = {
            getData: (type: string) => (type === "text/html" ? '<img src="https://example.com/photo.png">' : ""),
            items: [{ kind: "file", type: file.type, getAsFile: () => file }],
            files: [file],
        } as unknown as DataTransfer;

        const event = paste(editable, clipboard);
        await flush();

        expect(event.defaultPrevented).toBe(true);
        expect(upload).toHaveBeenCalledTimes(1);
        expect(editable.innerHTML).not.toContain("example.com");
    });
});

describe("images added by a paste holding text", () => {
    // The browser inserts the HTML of the paste at the start of the editor.
    const pasteHtmlFirst = (editable: HTMLElement, text: string, html: string) => {
        paste(editable, createClipboard({ text }));
        editable.insertAdjacentHTML("afterbegin", html);
    };

    it.each([
        ["before", pasteHtmlFirst],
        ["after", pasteHtml],
    ])("tells a copy of an existing image pasted %s it from the original", async (_, pasteWith) => {
        const { uploader } = createUploader();
        const $ = loadTrumbowyg({ uploader });
        const { editable } = createEditor(
            $,
            { "data-paste-image-mode": "Disabled" },
            `<p id="old">Old<img src="${PngDataUrl}"></p>`,
        );

        pasteWith(editable, "New", `<p id="new">New<img src="${PngDataUrl}"></p>`);
        await waitForTimeouts();

        expect(editable.querySelector("#old img")).not.toBeNull();
        expect(editable.querySelector("#new img")).toBeNull();
        expect(editable.querySelectorAll("[data-oc-paste-existing]")).toHaveLength(0);
    });

    it("keeps the existing images when the editor HTML is rewritten during the paste", async () => {
        const { uploader } = createUploader();
        const $ = loadTrumbowyg({ uploader });
        const { editable, textarea, editor } = createEditor(
            $,
            { "data-paste-image-mode": "Disabled" },
            `<p id="old">Old<img src="${PngDataUrl}"></p>`,
        );

        paste(editable, createClipboard({ text: "New" }));
        editable.insertAdjacentHTML("beforeend", `<p id="new">New<img src="https://example.com/a.png"></p>`);
        // As the allowTagsFromPaste plugin does after a paste.
        const html = editable.innerHTML;
        editable.innerHTML = html;
        editor.syncTextarea();
        expect(textarea.value).not.toContain("data-oc-paste-existing");
        await waitForTimeouts();

        expect(editable.querySelector("#old img")).not.toBeNull();
        expect(editable.querySelector("#new img")).toBeNull();
    });

    it.each(["https://example.com/a.png", "/media/a.png", "file:///C:/Temp/image001.png", "blob:https://example.com/1"])(
        "removes a pasted image from %s in Disabled mode",
        async (src) => {
            const { uploader } = createUploader();
            const $ = loadTrumbowyg({ uploader });
            const { editable, host } = createEditor($, { "data-paste-image-mode": "Disabled" });

            pasteHtml(editable, "Text", `<p>Text<img src="${src}"></p>`);
            await waitForTimeouts();

            expect(editable.querySelector("img")).toBeNull();
            expect(editable.textContent).toContain("Text");
            expect(statusText(host)).toBe("Pasted images are ignored in this editor.");
        },
    );

    it("keeps the pasted images with a web address in Media mode, and removes the local ones", async () => {
        const { uploader, upload } = createUploader();
        const $ = loadTrumbowyg({ uploader });
        const { editable, host } = createEditor($, mediaAttributes());

        pasteHtml(
            editable,
            "Text",
            `<p>Text<img id="web" src="https://example.com/a.png"><img id="relative" src="/media/a.png">` +
                `<img id="file" src="file:///C:/Temp/image001.png"><img id="blob" src="blob:https://example.com/1"></p>`,
        );
        await waitForTimeouts();
        await flush();

        expect(upload).not.toHaveBeenCalled();
        expect(Array.from(editable.querySelectorAll("img")).map((img) => img.id)).toEqual(["web", "relative"]);
        expect(statusText(host)).toBe(
            "The pasted images linking to files of this device were removed, as the site can't show them.",
        );
    });

    it("uploads the data: images and reports the local ones it removed", async () => {
        const { uploader, upload } = createUploader();
        const $ = loadTrumbowyg({ uploader });
        const { editable, host } = createEditor($, mediaAttributes());

        pasteHtml(editable, "Text", `<p>Text<img src="${PngDataUrl}"><img src="file:///C:/Temp/image001.png"></p>`);
        await waitForTimeouts();
        await flush();

        expect(upload).toHaveBeenCalledTimes(1);
        expect(editable.querySelector("img")).toBeNull();
        expect(editable.innerHTML).toContain("[image]");
        expect(statusText(host)).toBe(
            "The pasted images linking to files of this device were removed, as the site can't show them.",
        );
    });
});

describe("selection replaced by a paste, in the code view", () => {
    const pasteOverSelection = (editable: HTMLElement, clipboard: DataTransfer) => {
        const range = document.createRange();
        range.selectNodeContents(editable.querySelector("p")!);
        const selection = document.getSelection()!;
        selection.removeAllRanges();
        selection.addRange(range);
        const event = new Event("paste", { bubbles: true, cancelable: true });
        Object.defineProperty(event, "clipboardData", { value: clipboard });
        editable.dispatchEvent(event);
    };

    // As the code view button: the editor is written to the textarea, which is shown in its place.
    const showCode = (editor: Any) => {
        editor.syncTextarea();
        editor.$box[0].classList.replace("trumbowyg-editor-visible", "trumbowyg-editor-hidden");
    };

    it("writes the selected content to the textarea while the image uploads", async () => {
        const { uploader } = createUploader({ manual: true });
        const $ = loadTrumbowyg({ uploader });
        const { editable, textarea, editor } = createEditor($, mediaAttributes(), "<p>Selected text</p>");

        pasteOverSelection(editable, createClipboard({ files: [imageFile()] }));
        await flush();
        editor.syncTextarea();

        expect(editable.textContent).not.toContain("Selected text");
        expect(textarea.value).toContain("Selected text");
        expect(textarea.value).not.toContain("data-oc-paste");
    });

    it.each([
        ["fails", (pending: Deferred) => pending.reject(new Error("Forbidden"))],
        ["succeeds", (pending: Deferred) => pending.resolve({ filePath: "upload/pasted/a.png", url: "/media/a.png" })],
    ])("keeps the selected content when the upload %s in the code view", async (_, complete) => {
        const { uploader, pending } = createUploader({ manual: true });
        const $ = loadTrumbowyg({ uploader });
        const { editable, textarea, editor } = createEditor($, mediaAttributes(), "<p>Selected text</p>");

        pasteOverSelection(editable, createClipboard({ files: [imageFile()] }));
        await flush();
        showCode(editor);
        complete(pending[0]);
        await flush();

        expect(textarea.value).toContain("Selected text");
        expect(textarea.value).not.toContain("[image]");
        expect(editable.textContent).toContain("Selected text");
        expect(editable.querySelectorAll("[data-oc-paste]")).toHaveLength(0);
    });

    it("keeps the edits of the code view when the upload fails", async () => {
        const { uploader, pending } = createUploader({ manual: true });
        const $ = loadTrumbowyg({ uploader });
        const { editable, textarea, editor } = createEditor($, mediaAttributes(), "<p>Selected text</p>");

        pasteOverSelection(editable, createClipboard({ files: [imageFile()] }));
        await flush();
        showCode(editor);
        textarea.value = "<p>Selected text, edited</p>";
        pending[0].reject(new Error("Forbidden"));
        await flush();

        expect(textarea.value).toBe("<p>Selected text, edited</p>");
    });
});

describe("overlapping pastes", () => {
    // A second paste holding text, before the images of the first one were looked for.
    const pasteTwiceBeforeScans = (editable: HTMLElement) => {
        pasteHtml(editable, "First", `<p>First<img src="${PngDataUrl}"></p>`);
        pasteHtml(editable, "Second", `<p>Second<img src="${PngDataUrl}"></p>`);
    };

    it("leaves an existing image in Ignore mode", async () => {
        const { uploader } = createUploader();
        const $ = loadTrumbowyg({ uploader });
        const { editable, textarea } = createEditor(
            $,
            { "data-paste-image-mode": "Disabled" },
            `<p>Existing<img id="existing" src="${PngDataUrl}"></p>`,
        );

        pasteTwiceBeforeScans(editable);
        await waitForTimeouts();
        await flush();

        expect(editable.querySelector("#existing")).not.toBeNull();
        expect(editable.querySelectorAll("img")).toHaveLength(1);
        expect(editable.querySelectorAll("[data-oc-paste-existing]")).toHaveLength(0);
        expect(textarea.value).not.toContain("data-oc-paste-existing");
    });

    it("uploads only the pasted images in Media mode", async () => {
        const { uploader, upload } = createUploader();
        const $ = loadTrumbowyg({ uploader });
        const { editable } = createEditor($, mediaAttributes(), `<p>Existing<img id="existing" src="${PngDataUrl}"></p>`);

        pasteTwiceBeforeScans(editable);
        await waitForTimeouts();
        await flush();

        expect(upload).toHaveBeenCalledTimes(2);
        expect(editable.querySelector("#existing")?.getAttribute("src")).toBe(PngDataUrl);
        expect(editable.querySelectorAll("[data-oc-paste-existing]")).toHaveLength(0);
    });

    it("keeps the images a first paste linked to another site when a second paste follows", async () => {
        const { uploader, upload } = createUploader();
        const $ = loadTrumbowyg({ uploader });
        const { editable } = createEditor($, mediaAttributes());

        pasteHtml(editable, "First", `<p>First<img id="linked" src="https://example.com/a.png"></p>`);
        pasteHtml(editable, "Second", `<p>Second<img src="${PngDataUrl}"></p>`);
        await waitForTimeouts();
        await flush();

        expect(upload).toHaveBeenCalledTimes(1);
        expect(editable.querySelector("#linked")?.getAttribute("src")).toBe("https://example.com/a.png");
    });
});
