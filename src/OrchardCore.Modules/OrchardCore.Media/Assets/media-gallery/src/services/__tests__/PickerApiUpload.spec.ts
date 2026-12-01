import { describe, it, expect, vi, beforeEach } from "vitest";
import { isMediaUploadAvailable, uploadMediaFile } from "../../picker-api";

type UploadConfigElement = HTMLElement & {
  __uploadMediaFile?: (
    file: File,
    folder: string,
    options?: { onProgress?: (bytesUploaded: number, bytesTotal: number) => void },
  ) => Promise<unknown>;
};

function createConfigEl(upload?: UploadConfigElement["__uploadMediaFile"]): UploadConfigElement {
  const el = document.createElement("div") as UploadConfigElement;
  el.dataset.mediaPickerConfig = "";
  if (upload) {
    el.__uploadMediaFile = upload;
  }
  document.body.appendChild(el);
  return el;
}

const pngFile = () => new File(["png"], "pasted-1.png", { type: "image/png" });

describe("picker-api uploadMediaFile", () => {
  beforeEach(() => {
    document.body.innerHTML = "";
  });

  it("isn't available before the media-picker module registers the upload", () => {
    createConfigEl();

    expect(isMediaUploadAvailable()).toBe(false);
  });

  it("rejects when the media-picker module isn't loaded", async () => {
    createConfigEl();

    await expect(uploadMediaFile(pngFile(), "upload/pasted")).rejects.toThrow("The Media library is not available.");
  });

  it("uses the first config element that registered the upload", async () => {
    const uploaded = { filePath: "upload/pasted/pasted-1.png", url: "/media/upload/pasted/pasted-1.png", name: "pasted-1.png" };
    const upload = vi.fn().mockResolvedValue(uploaded);
    createConfigEl();
    createConfigEl(upload);
    const file = pngFile();

    expect(isMediaUploadAvailable()).toBe(true);
    await expect(uploadMediaFile(file, "upload/pasted")).resolves.toEqual(uploaded);
    expect(upload).toHaveBeenCalledWith(file, "upload/pasted", undefined);
  });

  it("passes the progress callback through", async () => {
    const onProgress = vi.fn();
    const upload = vi.fn(async (_file: File, _folder: string, options?: { onProgress?: typeof onProgress }) => {
      options?.onProgress?.(50, 200);
      return { filePath: "upload/pasted/pasted-1.png", url: "/media/upload/pasted/pasted-1.png", name: "pasted-1.png" };
    });
    createConfigEl(upload);

    await uploadMediaFile(pngFile(), "upload/pasted", { onProgress });

    expect(onProgress).toHaveBeenCalledWith(50, 200);
  });

  it("passes the upload errors through", async () => {
    createConfigEl(vi.fn().mockRejectedValue(new Error("Upload failed: 403")));

    await expect(uploadMediaFile(pngFile(), "upload/pasted")).rejects.toThrow("Upload failed: 403");
  });
});
