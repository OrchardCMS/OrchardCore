import EasyMDE from "easymde";
import { beforeAll, beforeEach, describe, expect, it, vi } from "vitest";
import initEasyMdeMediaPaste, { type EasyMdeEditor, type MediaPasteUploader } from "../easymde-media-paste";
import { hasPendingPasteUploads, type UploadedMediaFile } from "../trumbowyg-media-paste";

// The specs run the real EasyMDE and CodeMirror.

// eslint-disable-next-line @typescript-eslint/no-explicit-any
type Any = any;

beforeAll(() => {
    // jsdom has no layout, which CodeMirror measures.
    const rect = { left: 0, right: 0, top: 0, bottom: 0, width: 0, height: 0, x: 0, y: 0, toJSON: () => ({}) };
    Range.prototype.getBoundingClientRect = () => rect as DOMRect;
    Range.prototype.getClientRects = () => ({ length: 0, item: () => null, [Symbol.iterator]: [][Symbol.iterator] }) as Any;
});

beforeEach(() => {
    document.body.innerHTML = "";
});

type Deferred = { resolve: (file: UploadedMediaFile) => void; reject: (error: Error) => void };

const createUploader = (options: { available?: boolean; manual?: boolean } = {}) => {
    const pending: Deferred[] = [];
    const upload = vi.fn<MediaPasteUploader["upload"]>((file, folder) => {
        if (options.manual) {
            return new Promise((resolve, reject) => pending.push({ resolve, reject }));
        }

        return Promise.resolve({ filePath: `${folder}/${file.name}`, url: `/media/${folder}/${file.name}`, name: file.name });
    });

    const uploader: MediaPasteUploader = {
        isAvailable: () => options.available ?? true,
        upload,
    };

    return { uploader, upload, pending };
};

const mediaAttributes = { "data-paste-image-mode": "Media", "data-paste-image-folder": "upload/pasted" };

const createEditor = (attributes: Record<string, string> = {}, uploader = createUploader().uploader, text = "Hello") => {
    const form = document.createElement("form");
    const host = document.createElement("div");
    Object.entries(attributes).forEach(([name, value]) => host.setAttribute(name, value));
    const textarea = document.createElement("textarea");
    textarea.value = text;
    host.appendChild(textarea);
    form.appendChild(host);
    document.body.appendChild(form);

    const mde = new EasyMDE({ element: textarea, forceSync: true, autoDownloadFontAwesome: false, spellChecker: false });
    const handled = initEasyMdeMediaPaste(mde as unknown as EasyMdeEditor, uploader);
    const cm = mde.codemirror;
    cm.setCursor(cm.posFromIndex(text.length));

    return { form, host, textarea, mde, cm, handled };
};

const imageFile = (type = "image/png", size = 3) => new File(["x".repeat(size)], "image.png", { type });

const createClipboard = (options: { text?: string; files?: File[] }): DataTransfer => {
    const files = options.files ?? [];

    return {
        getData: (type: string) => (type === "text/plain" ? (options.text ?? "") : ""),
        items: files.map((file) => ({ kind: "file", type: file.type, getAsFile: () => file })),
        files,
        types: options.text ? ["text/plain"] : [],
    } as unknown as DataTransfer;
};

// Pastes in the input of CodeMirror, as the browser does.
const paste = (cm: Any, clipboard: DataTransfer) => {
    const event = new Event("paste", { bubbles: true, cancelable: true });
    Object.defineProperty(event, "clipboardData", { value: clipboard });
    cm.getInputField().dispatchEvent(event);
    return event;
};

const flush = async () => {
    for (let i = 0; i < 5; i++) {
        await Promise.resolve();
    }
};

const statusText = (host: HTMLElement) => host.querySelector(".easymde-paste-status")?.textContent ?? "";

describe("initEasyMdeMediaPaste", () => {
    it("leaves the editors in Default mode as they are", () => {
        const { upload, uploader } = createUploader();
        const { cm, handled } = createEditor({}, uploader);

        const event = paste(cm, createClipboard({ files: [imageFile()] }));

        expect(handled).toBe(false);
        expect(event.defaultPrevented).toBe(false);
        expect(upload).not.toHaveBeenCalled();
    });

    it("uploads a pasted image to the folder and inserts its shortcode at the caret", async () => {
        const { upload, uploader } = createUploader();
        const { cm, textarea, host } = createEditor(mediaAttributes, uploader);

        const event = paste(cm, createClipboard({ files: [imageFile()] }));
        await flush();

        expect(event.defaultPrevented).toBe(true);
        expect(upload).toHaveBeenCalledTimes(1);

        const [file, folder] = upload.mock.calls[0];
        expect(folder).toBe("upload/pasted");
        expect(file.name).toMatch(/^pasted-.+\.png$/);
        expect(cm.getValue()).toBe(`Hello [image]upload/pasted/${file.name}[/image]`);
        expect(textarea.value).toBe(cm.getValue());
        expect(statusText(host)).toBe("The pasted image was uploaded to the Media library.");
    });

    it("keeps the order of the images and the text typed while they upload", async () => {
        const { upload, uploader, pending } = createUploader({ manual: true });
        const { cm, form } = createEditor(mediaAttributes, uploader);

        paste(cm, createClipboard({ files: [imageFile("image/png"), imageFile("image/jpeg")] }));
        cm.replaceSelection("!");

        expect(hasPendingPasteUploads(form)).toBe(true);
        expect(cm.getValue()).toBe("Hello……!");

        pending[0].resolve({ filePath: "a.png", url: "/media/a.png", name: "a.png" });
        await flush();
        pending[1].resolve({ filePath: "b.jpg", url: "/media/b.jpg", name: "b.jpg" });
        await flush();

        expect(upload).toHaveBeenCalledTimes(2);
        expect(cm.getValue()).toBe("Hello [image]a.png[/image] [image]b.jpg[/image]!");
        expect(hasPendingPasteUploads(form)).toBe(false);
    });

    it("shows the progress of an upload in the title of its placeholder", async () => {
        const { upload, uploader, pending } = createUploader({ manual: true });
        const { cm } = createEditor(mediaAttributes, uploader);

        paste(cm, createClipboard({ files: [imageFile()] }));
        upload.mock.calls[0][2]!.onProgress!(50, 200);
        upload.mock.calls[0][2]!.onProgress!(100, 200);

        expect(cm.getAllMarks().map((mark: Any) => mark.title)).toEqual(["Uploading the pasted image... 50%"]);
        expect(cm.getValue()).toBe("Hello…");

        pending[0].resolve({ filePath: "a.png", url: "/media/a.png", name: "a.png" });
        await flush();

        expect(cm.getValue()).toBe("Hello [image]a.png[/image]");
    });

    it("blocks the submit of the form while an image uploads", async () => {
        const { uploader, pending } = createUploader({ manual: true });
        const { cm, form, host } = createEditor(mediaAttributes, uploader);
        const submitted = vi.fn((event: Event) => event.preventDefault());
        form.addEventListener("submit", submitted);

        paste(cm, createClipboard({ files: [imageFile()] }));
        form.dispatchEvent(new Event("submit", { cancelable: true }));

        expect(submitted).not.toHaveBeenCalled();
        expect(statusText(host)).toBe("Wait for the pasted images to be uploaded before saving.");

        pending[0].resolve({ filePath: "a.png", url: "/media/a.png", name: "a.png" });
        await flush();
        form.dispatchEvent(new Event("submit", { cancelable: true }));

        expect(submitted).toHaveBeenCalledTimes(1);
    });

    it.each([
        ["text and an image", { text: "World", files: [imageFile()] }],
        ["text only", { text: "World" }],
    ])("leaves a paste of %s to the editor", (_, clipboard) => {
        const { upload, uploader } = createUploader();
        const { cm } = createEditor(mediaAttributes, uploader);

        const event = paste(cm, createClipboard(clipboard));

        expect(event.defaultPrevented).toBe(false);
        expect(upload).not.toHaveBeenCalled();
    });

    it("ignores the pasted images in Disabled mode", () => {
        const { upload, uploader } = createUploader();
        const { cm, host, handled } = createEditor({ "data-paste-image-mode": "Disabled" }, uploader);

        const event = paste(cm, createClipboard({ files: [imageFile()] }));

        expect(handled).toBe(true);
        expect(event.defaultPrevented).toBe(true);
        expect(upload).not.toHaveBeenCalled();
        expect(cm.getValue()).toBe("Hello");
        expect(statusText(host)).toBe("Pasted images are ignored in this editor.");
    });

    it("reports a failed upload and removes its placeholder", async () => {
        const { uploader, pending } = createUploader({ manual: true });
        const { cm, host } = createEditor(mediaAttributes, uploader);

        paste(cm, createClipboard({ files: [imageFile()] }));
        pending[0].reject(new Error("Forbidden"));
        await flush();

        expect(cm.getValue()).toBe("Hello");
        expect(statusText(host)).toBe("The pasted image could not be uploaded: Forbidden");
    });

    it("puts back the text a failed paste replaced", async () => {
        const { uploader, pending } = createUploader({ manual: true });
        const { cm, host } = createEditor(mediaAttributes, uploader, "Hello World");

        cm.setSelection(cm.posFromIndex(6), cm.posFromIndex(11));
        paste(cm, createClipboard({ files: [imageFile(), imageFile()] }));
        expect(cm.getValue()).toBe("Hello ……");

        pending[0].reject(new Error("Forbidden"));
        await flush();
        pending[1].reject(new Error("Forbidden"));
        await flush();

        expect(cm.getValue()).toBe("Hello World");
        expect(statusText(host)).toBe("The pasted image could not be uploaded: Forbidden The pasted image could not be uploaded: Forbidden");
    });

    it("keeps the uploaded file when its placeholder was deleted while uploading", async () => {
        const { uploader, pending } = createUploader({ manual: true });
        const { cm, host } = createEditor(mediaAttributes, uploader);

        paste(cm, createClipboard({ files: [imageFile()] }));
        cm.setValue("Bye");
        pending[0].resolve({ filePath: "a.png", url: "/media/a.png", name: "a.png" });
        await flush();

        expect(cm.getValue()).toBe("Bye");
        expect(statusText(host)).toBe("The pasted image was uploaded to a.png but could not be inserted.");
    });

    it.each([
        ["an unsupported type", imageFile("image/svg+xml"), "This type of image can't be pasted: image/svg+xml"],
        ["a file too large", imageFile("image/png", 20), "The pasted image exceeds the maximum upload size of 0 KB."],
    ])("doesn't upload %s", async (_, file, message) => {
        const config = document.createElement("div");
        config.setAttribute("data-media-picker-config", "");
        config.setAttribute("data-max-file-size", "10");
        document.body.appendChild(config);

        const { upload, uploader } = createUploader();
        const { cm, host } = createEditor(mediaAttributes, uploader);

        paste(cm, createClipboard({ files: [file] }));
        await flush();

        expect(upload).not.toHaveBeenCalled();
        expect(cm.getValue()).toBe("Hello");
        expect(statusText(host)).toBe(message);
    });

    it("reports that the Media library isn't available", async () => {
        const { upload, uploader } = createUploader({ available: false });
        const { cm, host } = createEditor(mediaAttributes, uploader);

        paste(cm, createClipboard({ files: [imageFile()] }));
        await flush();

        expect(upload).not.toHaveBeenCalled();
        expect(statusText(host)).toBe("The Media library is not available, so the pasted image can't be uploaded.");
    });
});

describe("placeholders of the images uploading", () => {
    it("are never written to the textarea", async () => {
        const { uploader, pending } = createUploader({ manual: true });
        const { cm, textarea } = createEditor(mediaAttributes, uploader, "Hello World");

        cm.setSelection(cm.posFromIndex(6), cm.posFromIndex(11));
        paste(cm, createClipboard({ files: [imageFile(), imageFile()] }));
        cm.replaceSelection("!");

        expect(cm.getValue()).toBe("Hello ……!");
        expect(textarea.value).toBe("Hello World!");

        pending[0].resolve({ filePath: "a.png", url: "/media/a.png", name: "a.png" });
        await flush();

        expect(textarea.value).toBe("Hello  [image]a.png[/image]!");

        pending[1].resolve({ filePath: "b.png", url: "/media/b.png", name: "b.png" });
        await flush();

        expect(textarea.value).toBe(cm.getValue());
        expect(textarea.value).toBe("Hello  [image]a.png[/image] [image]b.png[/image]!");
    });

    it("are left out of the textarea when the form is saved by code", async () => {
        const { uploader } = createUploader({ manual: true });
        const { cm, textarea } = createEditor(mediaAttributes, uploader);

        paste(cm, createClipboard({ files: [imageFile()] }));
        cm.save();

        expect(textarea.value).toBe("Hello");
    });
});
