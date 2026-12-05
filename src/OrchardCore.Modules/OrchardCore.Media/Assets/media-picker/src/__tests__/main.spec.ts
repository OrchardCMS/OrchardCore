import { describe, it, expect, vi, beforeEach, afterEach } from "vitest";
import { nextTick } from "vue";

// ── Mocks (must be declared before any import that triggers main.ts) ────────

vi.mock("vue-final-modal", () => ({
  VueFinalModal: {
    name: "VueFinalModal",
    template: "<div><slot /></div>",
    props: ["modelValue"],
  },
  createVfm: () => ({ install: vi.fn() }),
}));

vi.mock("vue-final-modal/style.css", () => ({}));
vi.mock("../assets/css/field.css", () => ({}));

const mockStore: Record<string, string> = {};
const mockSetTranslations = vi.fn((t: Record<string, string>) => {
  Object.assign(mockStore, t);
});

vi.mock("@bloom/helpers/localizations", () => ({
  getTranslations: () => mockStore,
  setTranslations: mockSetTranslations,
}));

vi.mock("@media-gallery", () => ({
  mountMediaAppAsPicker: vi.fn(),
}));

// Stub the three field components so Vue can mount without real templates
vi.mock("../components/MediaFieldBasic.vue", () => ({
  default: {
    name: "MediaFieldBasic",
    template: "<div class='stub-basic' :data-max-file-size='config?.maxFileSize' :data-media-app-translations='config?.mediaAppTranslations' :data-signalr-enabled='config?.signalrEnabled' :data-disable-thumbnails='config?.disableThumbnails'></div>",
    props: ["config", "inputName"],
  },
}));

vi.mock("../components/MediaFieldAttached.vue", () => ({
  default: {
    name: "MediaFieldAttached",
    template: "<div class='stub-attached' :data-max-file-size='config?.maxFileSize'></div>",
    props: ["config", "inputName"],
  },
  // The interface re-export is only a type; we don't need a runtime value.
}));

vi.mock("../components/MediaFieldGallery.vue", () => ({
  default: {
    name: "MediaFieldGallery",
    template: "<div class='stub-gallery' :data-max-file-size='config?.maxFileSize'></div>",
    props: ["config", "inputName"],
  },
}));

// Stub PrimeVue so createFieldApp doesn't blow up
vi.mock("primevue/config", () => ({
  default: { install: vi.fn() },
}));

vi.mock("../components/MediaPickerModal.vue", () => ({
  default: {
    template: "<button :data-programmatic-size='maxFileSize' @click='onResolve([])'></button>",
    props: ["maxFileSize", "onResolve"],
  },
}));

// Stub FontAwesome so library.add / FontAwesomeIcon don't fail
vi.mock("@fortawesome/fontawesome-svg-core", () => ({
  library: { add: vi.fn() },
}));
vi.mock("@fortawesome/vue-fontawesome", () => ({
  FontAwesomeIcon: {
    name: "FontAwesomeIcon",
    template: "<i></i>",
    props: ["icon"],
  },
}));
vi.mock("@fortawesome/free-solid-svg-icons", () => ({ fas: {} }));
vi.mock("@fortawesome/free-regular-svg-icons", () => ({ far: {} }));

// ── Helpers ─────────────────────────────────────────────────────────────────

function createMountEl(
  type: string,
  attrs: Record<string, string> = {}
): HTMLElement {
  const el = document.createElement("div");
  el.dataset.mediaFieldType = type;
  el.dataset.inputName = "TestField";
  el.dataset.paths = "[]";
  el.dataset.mediaItemUrl = "/api/media";
  Object.entries(attrs).forEach(([k, v]) => {
    el.dataset[k] = v;
  });
  document.body.appendChild(el);
  return el;
}

// The MutationObserver callbacks run asynchronously.
function flushMutations(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, 0));
}

// observeAndInit keeps its registry and observer on window so they're shared across bundles;
// reset them so each fresh import of main.ts starts from a clean state.
function resetObserveAndInit() {
  window.__orchardCoreObserveAndInit?.observer?.disconnect();
  delete window.__orchardCoreObserveAndInit;
}

// ── Tests ───────────────────────────────────────────────────────────────────

describe("main.ts", () => {
  it.each(["basic", "attached", "gallery"])("reads the exact byte limit for %s fields", (type) => {
    const el = createMountEl(type, { maxFileSize: "1234567" });
    const mount = type === "basic" ? main.mountMediaField
      : type === "attached" ? main.mountAttachedMediaField : main.mountGalleryMediaField;
    const app = mount(el);
    expect(el.firstElementChild?.getAttribute("data-max-file-size")).toBe("1234567");
    app.unmount();
  });

  it("passes the byte limit to a programmatically opened picker", async () => {
    const result = main.openMediaPicker("{}", "/", "/api/media/Upload", ".jpg", true, 1234567);
    const button = document.querySelector<HTMLButtonElement>("[data-programmatic-size]")!;
    expect(button.dataset.programmaticSize).toBe("1234567");
    button.click();
    expect(await result).toEqual([]);
  });

  it("uses the rendered tenant limit for existing five-argument editor callers", async () => {
    const config = document.createElement("div");
    config.dataset.mediaPickerConfig = "";
    config.dataset.maxFileSize = "1234567";
    document.body.appendChild(config);
    const result = main.openMediaPicker("{}", "/", "/api/media/Upload", "", true);
    const button = document.querySelector<HTMLButtonElement>("[data-programmatic-size]")!;
    expect(button.dataset.programmaticSize).toBe("1234567");
    button.click();
    expect(await result).toEqual([]);
  });

  // We use dynamic import + vi.resetModules so the top-level autoMount()
  // runs against a clean DOM for every test.
  let main: typeof import("../main");

  beforeEach(async () => {
    document.body.innerHTML = "";
    mockSetTranslations.mockClear();
    resetObserveAndInit();
    vi.resetModules();
    main = await import("../main");
  });

  afterEach(() => {
    // Destroy any leftover Vue apps by clearing the DOM
    document.body.innerHTML = "";
  });

  // ── mountMediaField ─────────────────────────────────────────────────────

  describe("mountMediaField", () => {
    it("mounts a Vue app on the given element", () => {
      const el = createMountEl("basic");
      const app = main.mountMediaField(el);
      expect(app).toBeDefined();
      // The stub component should have rendered inside the element
      expect(el.querySelector(".stub-basic")).not.toBeNull();
    });

    it("reads config from data attributes", () => {
      const el = createMountEl("basic", {
        multiple: "true",
        allowMediaText: "true",
        allowAnchors: "true",
        allowedExtensions: ".jpg,.png",
        mediaGalleryTranslations: '{"Rename":"Umbenennen"}',
        basePath: "/media",
        uploadFilesUrl: "/api/upload",
      });

      // Mounting should succeed and call setTranslations
      main.mountMediaField(el);
      expect(mockSetTranslations).toHaveBeenCalled();
    });

    it("reads media-gallery translations from the rendered data attribute", () => {
      const el = createMountEl("basic", {
        mediaGalleryTranslations: '{"Rename":"Umbenennen","PagerFirstButton":"Erste"}',
      });

      const app = main.mountMediaField(el);

      expect(app).toBeDefined();
      expect(el.querySelector(".stub-basic")?.getAttribute("data-media-app-translations")).toBe(
        '{"Rename":"Umbenennen","PagerFirstButton":"Erste"}'
      );
    });

    it("reads translations with defaults when data-translations is absent", () => {
      const el = createMountEl("basic");
      main.mountMediaField(el);

      const lastCall =
        mockSetTranslations.mock.calls[
          mockSetTranslations.mock.calls.length - 1
        ];
      const translations = lastCall[0] as Record<string, string>;
      // Verify some default keys
      expect(translations.noImages).toBe("No images");
      expect(translations.addMedia).toBe("Add media");
      expect(translations.removeMedia).toBe("Remove");
      expect(translations.downloadMedia).toBe("Download");
      expect(translations.ok).toBe("OK");
      expect(translations.cancel).toBe("Cancel");
    });

    it("reads custom translations from data-translations", () => {
      const custom = { noImages: "Nothing here", addMedia: "Pick file" };
      const el = createMountEl("basic", {
        translations: JSON.stringify(custom),
      });
      main.mountMediaField(el);

      const lastCall =
        mockSetTranslations.mock.calls[
          mockSetTranslations.mock.calls.length - 1
        ];
      const translations = lastCall[0] as Record<string, string>;
      expect(translations.noImages).toBe("Nothing here");
      expect(translations.addMedia).toBe("Pick file");
      // Defaults still present for keys not overridden
      expect(translations.ok).toBe("OK");
    });
  });

  // ── mountAttachedMediaField ─────────────────────────────────────────────

  describe("mountAttachedMediaField", () => {
    it("reads attached config including uploadAction and tempUploadFolder", () => {
      const el = createMountEl("attached", {
        uploadAction: "/api/attached-upload",
        tempUploadFolder: "tmp-folder",
        maxUploadChunkSize: "2048",
      });
      const app = main.mountAttachedMediaField(el);
      expect(app).toBeDefined();
      expect(el.querySelector(".stub-attached")).not.toBeNull();
    });

    it("handles missing attached-specific attributes gracefully", () => {
      const el = createMountEl("attached");
      const app = main.mountAttachedMediaField(el);
      expect(app).toBeDefined();
    });
  });

  // ── mountGalleryMediaField ──────────────────────────────────────────────

  describe("mountGalleryMediaField", () => {
    it("mounts a gallery field on the element", () => {
      const el = createMountEl("gallery");
      const app = main.mountGalleryMediaField(el);
      expect(app).toBeDefined();
      expect(el.querySelector(".stub-gallery")).not.toBeNull();
    });
  });

  // ── readConfig (tested indirectly via mount functions) ──────────────────

  describe("readConfig (via mountMediaField)", () => {
    it("parses paths JSON", () => {
      const paths = [{ path: "img/a.jpg" }, { path: "img/b.png", mediaText: "alt" }];
      const el = createMountEl("basic", {
        paths: JSON.stringify(paths),
      });
      // If paths were invalid the component would receive an empty array;
      // we verify the mount succeeds (no throw) with valid JSON.
      const app = main.mountMediaField(el);
      expect(app).toBeDefined();
    });

    it("handles invalid JSON for paths without throwing", () => {
      const el = createMountEl("basic", {
        paths: "NOT_JSON{{{",
      });
      // Should not throw – falls back to []
      const app = main.mountMediaField(el);
      expect(app).toBeDefined();
    });

    it("reads boolean attributes correctly", () => {
      const elTrue = createMountEl("basic", {
        multiple: "true",
        allowMediaText: "true",
        allowAnchors: "true",
      });
      // Mounts fine with booleans set to true
      expect(() => main.mountMediaField(elTrue)).not.toThrow();

      const elFalse = createMountEl("basic", {
        multiple: "false",
        allowMediaText: "false",
        allowAnchors: "false",
      });
      expect(() => main.mountMediaField(elFalse)).not.toThrow();
    });

    it("parses data-signalr-enabled into config.signalrEnabled", () => {
      const elOn = createMountEl("basic", { signalrEnabled: "true" });
      main.mountMediaField(elOn);
      expect(elOn.querySelector(".stub-basic")?.getAttribute("data-signalr-enabled")).toBe("true");

      // Absent attribute must default to disabled.
      const elOff = createMountEl("basic");
      main.mountMediaField(elOff);
      expect(elOff.querySelector(".stub-basic")?.getAttribute("data-signalr-enabled")).toBe("false");
    });

    it("parses data-disable-thumbnails", () => {
      const el = createMountEl("basic", { disableThumbnails: "true" });
      main.mountMediaField(el);
      expect(el.querySelector(".stub-basic")?.getAttribute("data-disable-thumbnails")).toBe("true");
    });

    it("defaults disableThumbnails to false when the attribute is absent", () => {
      const el = createMountEl("basic");
      main.mountMediaField(el);
      expect(el.querySelector(".stub-basic")?.getAttribute("data-disable-thumbnails")).toBe("false");
    });
  });

  // ── readTranslations (tested indirectly via mount) ──────────────────────

  describe("readTranslations (via mountMediaField)", () => {
    it("falls back to defaults when data-translations is missing", () => {
      const el = createMountEl("basic");
      main.mountMediaField(el);

      const lastCall =
        mockSetTranslations.mock.calls[
          mockSetTranslations.mock.calls.length - 1
        ];
      const t = lastCall[0] as Record<string, string>;
      expect(t.selectMedia).toBe("Select Media");
      expect(t.loadingMediaBrowser).toBe("Loading media browser...");
    });

    it("falls back to defaults when data-translations contains invalid JSON", () => {
      const el = createMountEl("basic", {
        translations: "INVALID{{{",
      });
      main.mountMediaField(el);

      const lastCall =
        mockSetTranslations.mock.calls[
          mockSetTranslations.mock.calls.length - 1
        ];
      const t = lastCall[0] as Record<string, string>;
      expect(t.noImages).toBe("No images");
    });

    it("merges custom translations over defaults", () => {
      const el = createMountEl("basic", {
        translations: JSON.stringify({
          dropFiles: "Drag & drop",
          uploads: "Uploading...",
        }),
      });
      main.mountMediaField(el);

      const lastCall =
        mockSetTranslations.mock.calls[
          mockSetTranslations.mock.calls.length - 1
        ];
      const t = lastCall[0] as Record<string, string>;
      expect(t.dropFiles).toBe("Drag & drop");
      expect(t.uploads).toBe("Uploading...");
      // Un-overridden defaults remain
      expect(t.clearErrors).toBe("Clear errors");
    });
  });

  // ── autoMount ───────────────────────────────────────────────────────────

  describe("autoMount", () => {
    it("auto-mounts elements with data-media-field-type on import", async () => {
      // We need a fresh import with elements already in the DOM.
      document.body.innerHTML = "";
      const el = createMountEl("basic");
      // Remove any mounted marker from a previous test
      delete el.dataset.mediaFieldMounted;

      vi.resetModules();
      await import("../main");

      expect(el.dataset.mediaFieldMounted).toBe("true");
      expect(el.querySelector(".stub-basic")).not.toBeNull();
    });

    it("auto-mounts multiple element types", async () => {
      document.body.innerHTML = "";
      const basicEl = createMountEl("basic");
      const attachedEl = createMountEl("attached");
      const galleryEl = createMountEl("gallery");

      vi.resetModules();
      await import("../main");

      expect(basicEl.dataset.mediaFieldMounted).toBe("true");
      expect(attachedEl.dataset.mediaFieldMounted).toBe("true");
      expect(galleryEl.dataset.mediaFieldMounted).toBe("true");
    });

    it("skips elements that are already mounted", async () => {
      document.body.innerHTML = "";
      const el = createMountEl("basic");
      el.dataset.mediaFieldMounted = "true";

      vi.resetModules();
      await import("../main");

      // The stub component should NOT be rendered because autoMount skipped it
      expect(el.querySelector(".stub-basic")).toBeNull();
    });

    it("ignores elements with unknown media-field-type", async () => {
      document.body.innerHTML = "";
      const el = createMountEl("unknown-type");

      vi.resetModules();
      await import("../main");

      // Should not be marked as mounted
      expect(el.dataset.mediaFieldMounted).toBeUndefined();
    });

    // The Flow and Bag part editors fetch widget editors via AJAX and insert them after the
    // module has been evaluated, which only happens once per page.
    it("mounts fields inserted after the module loaded", async () => {
      const container = document.createElement("div");
      container.innerHTML = `
        <div data-media-field-type="basic" data-input-name="A" data-paths="[]"></div>
        <div data-media-field-type="gallery" data-input-name="B" data-paths="[]"></div>`;
      document.body.appendChild(container);

      await flushMutations();

      const [basicEl, galleryEl] = Array.from(container.querySelectorAll<HTMLElement>("[data-media-field-type]"));
      expect(basicEl.dataset.mediaFieldMounted).toBe("true");
      expect(basicEl.querySelector(".stub-basic")).not.toBeNull();
      expect(galleryEl.dataset.mediaFieldMounted).toBe("true");
      expect(galleryEl.querySelector(".stub-gallery")).not.toBeNull();
    });

    it("mounts a field directly inserted after the module loaded only once", async () => {
      const el = createMountEl("basic");

      await flushMutations();

      expect(el.dataset.mediaFieldMounted).toBe("true");
      expect(el.querySelectorAll(".stub-basic")).toHaveLength(1);

      // Moving the element (e.g. reordering widgets) must not mount it again.
      document.body.appendChild(el);
      await flushMutations();

      expect(el.querySelectorAll(".stub-basic")).toHaveLength(1);
    });

    it("registers openMediaPicker on config elements inserted after the module loaded", async () => {
      const config = document.createElement("div") as HTMLElement & { __openMediaPicker?: unknown };
      config.dataset.mediaPickerConfig = "";
      document.body.appendChild(config);

      await flushMutations();

      expect(config.__openMediaPicker).toBe(main.openMediaPicker);
    });
  });

  // ── uploadMediaFile ─────────────────────────────────────────────────────

  describe("uploadMediaFile", () => {
    type UploadConfigElement = HTMLElement & {
      __uploadMediaFile?: (
        file: File,
        folder: string,
        options?: { onProgress?: (bytesUploaded: number, bytesTotal: number) => void },
      ) => Promise<unknown>;
    };

    type Listener = (event: { lengthComputable?: boolean; loaded?: number; total?: number }) => void;

    // An XMLHttpRequest sending nothing, answered by the respond function of the test once sent.
    class FakeXhr {
      static instances: FakeXhr[] = [];
      static respond: (xhr: FakeXhr) => void = () => {};

      method = "";
      url = "";
      headers: Record<string, string> = {};
      body: FormData | null = null;
      status = 0;
      responseText = "";
      private listeners: Record<string, Listener[]> = {};
      private uploadListeners: Record<string, Listener[]> = {};

      upload = {
        addEventListener: (type: string, listener: Listener) => {
          (this.uploadListeners[type] ??= []).push(listener);
        },
      };

      addEventListener(type: string, listener: Listener) {
        (this.listeners[type] ??= []).push(listener);
      }

      open(method: string, url: string) {
        this.method = method;
        this.url = url;
      }

      setRequestHeader(name: string, value: string) {
        this.headers[name] = value;
      }

      send(body: FormData) {
        this.body = body;
        FakeXhr.instances.push(this);
        queueMicrotask(() => FakeXhr.respond(this));
      }

      progress(loaded: number, total: number, lengthComputable = true) {
        this.uploadListeners.progress?.forEach((l) => l({ lengthComputable, loaded, total }));
      }

      reply(status: number, body: unknown) {
        this.status = status;
        this.responseText = typeof body === "string" ? body : JSON.stringify(body);
        this.listeners.load?.forEach((l) => l({}));
      }

      fail() {
        this.listeners.error?.forEach((l) => l({}));
      }
    }

    function replyWith(status: number, body: unknown) {
      FakeXhr.respond = (xhr) => xhr.reply(status, body);
    }

    const uploadedBody = {
      files: [{ name: "pasted-1.png", filePath: "upload/pasted/pasted-1.png", url: "/media/upload/pasted/pasted-1.png?v=1" }],
    };

    function createConfigEl(attrs: Record<string, string> = {}): UploadConfigElement {
      const el = document.createElement("div") as UploadConfigElement;
      el.dataset.mediaPickerConfig = "";
      el.dataset.uploadFilesUrl = "/tenant/api/media/Upload";
      Object.entries(attrs).forEach(([k, v]) => {
        el.dataset[k] = v;
      });
      document.body.appendChild(el);
      return el;
    }

    function addAntiForgeryToken(value = "token-123") {
      const input = document.createElement("input");
      input.name = "__RequestVerificationToken";
      input.value = value;
      document.body.appendChild(input);
    }

    // Imports a fresh main.ts with a mocked authentication module.
    async function importWithAuth(auth: { configured: boolean; token: string | null }) {
      const configureMediaAuth = vi.fn();
      vi.doMock("@media-gallery-auth", () => ({
        configureMediaAuth,
        isAuthConfigured: () => auth.configured,
        getAccessToken: async () => auth.token,
      }));
      vi.resetModules();
      resetObserveAndInit();
      const fresh = await import("../main");
      return { fresh, configureMediaAuth };
    }

    const pngFile = () => new File(["png"], "pasted-1.png", { type: "image/png" });

    beforeEach(() => {
      FakeXhr.instances = [];
      replyWith(200, uploadedBody);
      vi.stubGlobal("XMLHttpRequest", FakeXhr);
    });

    afterEach(() => {
      vi.unstubAllGlobals();
      vi.doUnmock("@media-gallery-auth");
    });

    it("registers an upload function bound to the upload URL of its config element", async () => {
      addAntiForgeryToken();
      const config = createConfigEl();

      await flushMutations();
      const result = await config.__uploadMediaFile!(pngFile(), "upload/pasted");

      expect(result).toEqual({
        filePath: "upload/pasted/pasted-1.png",
        url: "/media/upload/pasted/pasted-1.png?v=1",
        name: "pasted-1.png",
      });
      expect(FakeXhr.instances).toHaveLength(1);
      const xhr = FakeXhr.instances[0];
      expect(xhr.url).toBe("/tenant/api/media/Upload?path=upload%2Fpasted");
      expect(xhr.method).toBe("POST");
      expect(xhr.headers).toEqual({});
      expect((xhr.body!.get("files") as File).name).toBe("pasted-1.png");
      expect(xhr.body!.get("__RequestVerificationToken")).toBe("token-123");
    });

    it("reports the progress of the upload", async () => {
      const onProgress = vi.fn();
      FakeXhr.respond = (xhr) => {
        xhr.progress(50, 200);
        xhr.progress(0, 0, false);
        xhr.progress(200, 200);
        xhr.reply(200, uploadedBody);
      };

      await main.uploadMediaFile(pngFile(), "upload/pasted", "/api/media/Upload", { onProgress });

      expect(onProgress.mock.calls).toEqual([[50, 200], [200, 200]]);
    });

    it("shows the uploads of the registered function in the upload toast, with their progress", async () => {
      const config = createConfigEl({
        translations: JSON.stringify({ Uploads: "Envois", Errors: "Erreurs", ClearErrors: "Effacer" }),
      });
      const onProgress = vi.fn();
      let release: () => void = () => {};
      FakeXhr.respond = (xhr) => {
        xhr.progress(50, 200);
        release = () => xhr.reply(200, uploadedBody);
      };

      await flushMutations();
      const upload = config.__uploadMediaFile!(pngFile(), "upload/pasted", { onProgress });
      await flushMutations();
      const toast = document.querySelector<HTMLElement>(".mf-upload-toast")!;

      expect(onProgress).toHaveBeenCalledWith(50, 200);
      expect(toast.querySelector<HTMLElement>(".mf-upload-toast-progress-bar")!.style.width).toBe("25%");
      expect(toast.textContent).toContain("Envois");
      expect(toast.textContent).toContain("pasted-1.png");

      release();
      await upload;
      await nextTick();

      expect(toast.querySelector(".fa-check")).not.toBeNull();
    });

    it("shows the errors of the registered function in the upload toast", async () => {
      const config = createConfigEl();
      replyWith(200, { files: [{ name: "pasted-1.png", error: "A file with this name already exists." }] });

      await flushMutations();
      await expect(config.__uploadMediaFile!(pngFile(), "upload/pasted")).rejects.toThrow("A file with this name already exists.");
      await nextTick();

      expect(document.querySelector(".mf-upload-toast-error")?.textContent).toContain("A file with this name already exists.");
    });

    it("maps a mediaPath to the file path", async () => {
      replyWith(200, { files: [{ mediaPath: "upload/pasted/pasted-1.png", url: "/media/upload/pasted/pasted-1.png" }] });

      const result = await main.uploadMediaFile(pngFile(), "upload/pasted", "/api/media/Upload");

      expect(result.filePath).toBe("upload/pasted/pasted-1.png");
      expect(result.name).toBe("pasted-1.png");
    });

    it("rejects with the error the server reports for the file", async () => {
      replyWith(200, { files: [{ name: "pasted-1.png", filePath: null, error: "A file with this name already exists in the current folder." }] });

      await expect(main.uploadMediaFile(pngFile(), "upload/pasted", "/api/media/Upload"))
        .rejects.toThrow("A file with this name already exists in the current folder.");
    });

    it("rejects with the detail of a problem response", async () => {
      replyWith(400, { title: "Bad Request", detail: "The antiforgery token is invalid." });

      await expect(main.uploadMediaFile(pngFile(), "upload/pasted", "/api/media/Upload"))
        .rejects.toThrow("The antiforgery token is invalid.");
    });

    it("rejects with the status of a response without details", async () => {
      replyWith(403, "<html>Forbidden</html>");

      await expect(main.uploadMediaFile(pngFile(), "upload/pasted", "/api/media/Upload"))
        .rejects.toThrow("Upload failed: 403");
    });

    it("rejects when the request fails", async () => {
      FakeXhr.respond = (xhr) => xhr.fail();

      await expect(main.uploadMediaFile(pngFile(), "upload/pasted", "/api/media/Upload")).rejects.toThrow("Network error");
    });

    it.each([
      [{ files: [] }, "No files in response"],
      [{}, "No files in response"],
      [{ files: [{ name: "pasted-1.png" }] }, "Invalid response"],
      ["<html></html>", "Invalid response"],
    ])("rejects the incomplete response %j", async (body, message) => {
      replyWith(200, body);

      await expect(main.uploadMediaFile(pngFile(), "upload/pasted", "/api/media/Upload")).rejects.toThrow(message);
    });

    it("rejects without an upload URL and sends no request", async () => {
      await expect(main.uploadMediaFile(pngFile(), "upload/pasted", "")).rejects.toThrow("The upload URL is missing.");
      expect(FakeXhr.instances).toHaveLength(0);
    });

    it("sends the bearer token in bearer mode", async () => {
      const { fresh } = await importWithAuth({ configured: true, token: "access-token" });

      await fresh.uploadMediaFile(pngFile(), "upload/pasted", "/api/media/Upload");

      expect(FakeXhr.instances[0].headers).toEqual({ Authorization: "Bearer access-token" });
    });

    it("rejects in bearer mode when no token can be acquired, and sends no request", async () => {
      const { fresh } = await importWithAuth({ configured: true, token: null });

      await expect(fresh.uploadMediaFile(pngFile(), "upload/pasted", "/api/media/Upload"))
        .rejects.toThrow("The access token to the Media API could not be acquired.");
      expect(FakeXhr.instances).toHaveLength(0);
    });

    it("configures the bearer authentication from a config element in bearer mode", async () => {
      document.body.innerHTML = "";
      createConfigEl({ apiAuthScheme: "Bearer", basePath: "/tenant/" });

      const { configureMediaAuth } = await importWithAuth({ configured: false, token: null });

      expect(configureMediaAuth).toHaveBeenCalledWith({ basePath: "/tenant/" });
    });

    it("lets a media field decide the mode when a config element doesn't render it", async () => {
      document.body.innerHTML = "";
      createConfigEl();

      const { configureMediaAuth } = await importWithAuth({ configured: false, token: null });

      expect(configureMediaAuth).not.toHaveBeenCalled();

      createMountEl("basic", { apiAuthScheme: "Bearer", basePath: "/" });
      await flushMutations();

      expect(configureMediaAuth).toHaveBeenCalledWith({ basePath: "/" });
    });
  });
});
