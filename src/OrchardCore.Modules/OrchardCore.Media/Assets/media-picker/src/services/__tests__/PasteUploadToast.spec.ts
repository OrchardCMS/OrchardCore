import { describe, it, expect, vi, beforeEach, afterEach } from "vitest";
import { nextTick } from "vue";

const mockStore: Record<string, string> = {};

vi.mock("@bloom/helpers/localizations", () => ({
  getTranslations: () => mockStore,
  setTranslations: (t: Record<string, string>) => Object.assign(mockStore, t),
}));

describe("PasteUploadToast", () => {
  let trackUpload: typeof import("../PasteUploadToast").trackUpload;
  let SuccessDisplayTime: number;

  const pngFile = (name = "pasted-1.png") => new File(["png"], name, { type: "image/png" });

  // An upload that the test completes.
  function deferredUpload() {
    let report: (bytesUploaded: number, bytesTotal: number) => void = () => {};
    let resolve: (value: string) => void = () => {};
    let reject: (error: Error) => void = () => {};
    const upload = (onProgress: typeof report) => {
      report = onProgress;
      return new Promise<string>((res, rej) => {
        resolve = res;
        reject = rej;
      });
    };

    return {
      upload,
      progress: (bytesUploaded: number, bytesTotal: number) => report(bytesUploaded, bytesTotal),
      resolve: (value: string) => resolve(value),
      reject: (error: Error) => reject(error),
    };
  }

  const toasts = () => document.querySelectorAll<HTMLElement>(".mf-upload-toast");
  const items = () => Array.from(toasts()[0]?.querySelectorAll<HTMLElement>(".tw\\:px-3") ?? []);

  beforeEach(async () => {
    document.body.innerHTML = "";
    Object.keys(mockStore).forEach((key) => delete mockStore[key]);
    vi.resetModules();
    ({ trackUpload, SuccessDisplayTime } = await import("../PasteUploadToast"));
  });

  afterEach(() => {
    vi.useRealTimers();
    document.body.innerHTML = "";
  });

  it("mounts one toast for all the uploads, and shows their progress", async () => {
    const first = deferredUpload();
    const second = deferredUpload();

    void trackUpload(pngFile("pasted-1.png"), first.upload);
    void trackUpload(pngFile("pasted-2.png"), second.upload);
    first.progress(30, 100);
    await nextTick();

    expect(toasts()).toHaveLength(1);
    expect(items()).toHaveLength(2);
    expect(items()[0].querySelector<HTMLElement>(".mf-upload-toast-progress-bar")!.style.width).toBe("30%");
    expect(items()[1].querySelector<HTMLElement>(".mf-upload-toast-progress-bar")!.style.width).toBe("0%");
    expect(toasts()[0].textContent).toContain("(2)");
  });

  it("resolves with the result of the upload, and removes it from the toast a while after", async () => {
    vi.useFakeTimers();
    const upload = deferredUpload();

    const result = trackUpload(pngFile(), upload.upload);
    upload.resolve("uploaded");

    await expect(result).resolves.toBe("uploaded");
    await nextTick();
    expect(items()[0].querySelector(".fa-check")).not.toBeNull();

    vi.advanceTimersByTime(SuccessDisplayTime);
    await nextTick();
    expect(items()).toHaveLength(0);
  });

  it("rejects with the error of the upload, and keeps it in the toast until it is dismissed", async () => {
    vi.useFakeTimers();
    const upload = deferredUpload();

    const result = trackUpload(pngFile(), upload.upload);
    upload.reject(new Error("Upload failed: 403"));

    await expect(result).rejects.toThrow("Upload failed: 403");
    vi.advanceTimersByTime(SuccessDisplayTime);
    await nextTick();
    expect(toasts()[0].querySelector(".mf-upload-toast-error")!.textContent).toContain("Upload failed: 403");

    items()[0].querySelector<HTMLButtonElement>("button")!.click();
    await nextTick();
    expect(items()).toHaveLength(0);
  });

  it("is localized with the media-gallery localizations of the editors", async () => {
    const upload = deferredUpload();

    void trackUpload(pngFile(), upload.upload, JSON.stringify({ Uploads: "Envois", Errors: "Erreurs", ClearErrors: "Effacer" }));
    await nextTick();

    expect(mockStore).toMatchObject({ uploads: "Envois", errors: "Erreurs", clearErrors: "Effacer" });
    expect(toasts()[0].textContent).toContain("Envois");
  });

  it("keeps the texts of the media fields without localizations", async () => {
    mockStore.uploads = "Envois";
    const upload = deferredUpload();

    void trackUpload(pngFile(), upload.upload, "not json");
    await nextTick();

    expect(mockStore).toMatchObject({ uploads: "Envois", errors: "Errors", clearErrors: "Clear Errors" });
  });
});
