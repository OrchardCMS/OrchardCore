import { ref, toRaw, type Ref } from "vue";
import Uppy, { debugLogger } from "@uppy/core";
import Tus from "@uppy/tus";
import { getTranslations } from "@bloom/helpers/localizations";
import { humanFileSize } from "@bloom/media/utils";
import { normalizeMediaPath } from "./MediaPath";
import { authorizedFetch } from "./authorizedFetch";
import { getAccessToken, isAuthConfigured } from "@media-gallery-auth";

export interface IUploadFileEntry {
  name: string;
  percentage: number;
  errorMessage: string;
  success: boolean;
}

export interface IFieldUploadConfig {
  uploadAction: string;
  tempUploadFolder: string;
  maxUploadChunkSize?: number;
  maxFileSize?: number;
  debugEnabled?: boolean;
  tusEnabled?: boolean;
  tusEndpointUrl?: string;
  tusFileInfoUrl?: string;
}

function normalizeUploadedFileResult(serverFile: UploadedFileResult): UploadedFileResult {
  const mediaPath = normalizeMediaPath(serverFile.mediaPath) ?? normalizeMediaPath(serverFile.filePath);

  return {
    ...serverFile,
    mediaPath: mediaPath ?? "",
  };
}

function getAntiForgeryToken(): string {
  const input = document.querySelector<HTMLInputElement>(
    'input[name="__RequestVerificationToken"]'
  );
  return input?.value || "";
}

// The detail of a problem response, e.g. when the user isn't allowed to upload to the folder, or the status.
function readUploadError(xhr: XMLHttpRequest): string {
  try {
    const problem = JSON.parse(xhr.responseText);
    if (problem?.detail || problem?.title) {
      return problem.detail || problem.title;
    }
  } catch {
    // Not a problem response.
  }

  return `Upload failed: ${xhr.status}`;
}

/**
 * Uploads one file to a folder with the upload endpoint. Rejects when the request fails, or with the error the server
 * reports for the file.
 *
 * @param file The file to upload.
 * @param fileName The name given to the uploaded file.
 * @param folder The destination folder.
 * @param uploadAction The URL of the upload endpoint.
 * @param onProgress Called as the file is sent, with the bytes sent and the bytes to send.
 */
export async function uploadFile(
  file: File,
  fileName: string,
  folder: string,
  uploadAction: string,
  onProgress: (bytesUploaded: number, bytesTotal: number) => void
): Promise<UploadedFileResult> {
  const formData = new FormData();
  formData.append("files", file, fileName);
  formData.append("__RequestVerificationToken", getAntiForgeryToken());

  // Acquire the bearer token up front (the Promise executor below is synchronous). Null in
  // cookie mode, where the ambient cookie + the antiforgery token above authenticate instead.
  const bearerToken = isAuthConfigured() ? await getAccessToken() : null;

  const xhr = new XMLHttpRequest();
  return new Promise<UploadedFileResult>((resolve, reject) => {
    xhr.upload.addEventListener("progress", (e) => {
      if (e.lengthComputable) {
        onProgress(e.loaded, e.total);
      }
    });

    xhr.addEventListener("load", () => {
      if (xhr.status >= 200 && xhr.status < 300) {
        try {
          const resp = JSON.parse(xhr.responseText);
          if (resp.files && resp.files.length > 0) {
            const serverFile = normalizeUploadedFileResult(resp.files[0]);
            if (serverFile.error) {
              reject(new Error(serverFile.error));
            } else {
              resolve(serverFile);
            }
          } else {
            reject(new Error("No files in response"));
          }
        } catch {
          reject(new Error("Invalid response"));
        }
      } else {
        reject(new Error(readUploadError(xhr)));
      }
    });

    xhr.addEventListener("error", () => {
      reject(new Error("Network error"));
    });

    // The upload endpoint reads the destination folder from the query string, as the media library uploader sends it.
    const separator = uploadAction.includes("?") ? "&" : "?";
    xhr.open("POST", `${uploadAction}${separator}path=${encodeURIComponent(folder)}`);
    if (bearerToken) {
      xhr.setRequestHeader("Authorization", `Bearer ${bearerToken}`);
    }
    xhr.send(formData);
  });
}

/**
 * Per-instance upload state and logic for attached media fields.
 * Supports both traditional XHR uploads and TUS resumable uploads.
 */
export function useFieldUpload(config: IFieldUploadConfig) {
  const files: Ref<IUploadFileEntry[]> = ref([]);
  const isTus = !!config.tusEnabled && !!config.tusEndpointUrl;

  function generateUUID(): string {
    return "xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx".replace(/[xy]/g, (c) => {
      const r = Math.trunc(Math.random() * 16);
      const v = c === "x" ? r : (r & 0x3) | 0x8;
      return v.toString(16);
    });
  }

  /**
   * Upload a single file via TUS protocol.
   * Creates a per-file Uppy instance, uploads, then fetches metadata from the server.
   */
  async function uploadFileTus(
    file: File,
    entry: IUploadFileEntry
  ): Promise<UploadedFileResult | null> {
    const uppy = new Uppy({
      autoProceed: false,
      logger: config.debugEnabled ? debugLogger : undefined,
    });
    uppy.use(Tus, {
      endpoint: config.tusEndpointUrl!,
      // Attach a fresh bearer token per request in bearer mode; no-op in cookie mode.
      onBeforeRequest: async (req) => {
        if (!isAuthConfigured()) {
          return;
        }
        const token = await getAccessToken();
        if (token) {
          req.setHeader("Authorization", `Bearer ${token}`);
        }
      },
      retryDelays: [0, 1000, 3000, 5000],
      chunkSize:
        config.maxUploadChunkSize && config.maxUploadChunkSize > 0
          ? config.maxUploadChunkSize
          : 5 * 1024 * 1024,
      removeFingerprintOnSuccess: true,
    });

    uppy.addFile({
      source: "media-field",
      name: file.name,
      type: file.type,
      data: file,
      meta: {
        destinationPath: config.tempUploadFolder,
        fileName: file.name,
      },
    });

    return new Promise<UploadedFileResult | null>((resolve, reject) => {
      uppy.on("progress", (progress) => {
        const uppyFile = uppy.getFiles()[0];
        entry.percentage = uppyFile?.progress?.percentage ?? progress;
      });

      // eslint-disable-next-line @typescript-eslint/no-explicit-any
      uppy.on("upload-success", async (uppyFile: any, response: any) => {
        if (!response?.uploadURL) {
          reject(new Error("No upload URL in TUS response"));
          return;
        }

        const uploadId = response.uploadURL.split("/").pop();
        const fileInfoUrl = `${config.tusFileInfoUrl}/${uploadId}`;

        try {
          const res = await authorizedFetch(fileInfoUrl);
          if (res.ok) {
            const serverFile = normalizeUploadedFileResult(await res.json());
            resolve({
              ...serverFile,
              isNew: true,
              attachedFileName: file.name,
            });
          } else {
            reject(new Error(`TUS file info request failed: ${res.status}`));
          }
        } catch (err) {
          reject(err);
        } finally {
          uppy.destroy();
        }
      });

      uppy.on("upload-error", (_file, error) => {
        uppy.destroy();
        reject(error || new Error("TUS upload failed"));
      });

      uppy.upload();
    });
  }

  /**
   * Upload a single file via XHR (legacy approach).
   */
  async function uploadFileXhr(
    file: File,
    entry: IUploadFileEntry
  ): Promise<UploadedFileResult | null> {
    const serverFile = await uploadFile(
      file,
      generateUUID() + file.name,
      config.tempUploadFolder,
      config.uploadAction,
      (bytesUploaded, bytesTotal) => {
        entry.percentage = Math.round((bytesUploaded / bytesTotal) * 100);
      }
    );

    return {
      ...serverFile,
      isNew: true,
      attachedFileName: file.name,
    };
  }

  /**
   * Upload a list of File objects.
   * Uses TUS when enabled, otherwise falls back to XHR.
   */
  async function uploadFiles(
    fileList: File[]
  ): Promise<{ uploaded: UploadedFileResult[]; errors: string[] }> {
    const uploaded: UploadedFileResult[] = [];
    const errors: string[] = [];

    for (const file of fileList) {
      if (config.maxFileSize && config.maxFileSize > 0 && file.size > config.maxFileSize) {
        const t = getTranslations();
        const sizeStr = humanFileSize(config.maxFileSize);
        const message = t.fileTooLarge.replace("{0}", sizeStr);
        const entry: IUploadFileEntry = {
          name: file.name,
          percentage: 0,
          errorMessage: message,
          success: false,
        };
        files.value.push(entry);
        errors.push(`${file.name}: ${entry.errorMessage}`);
        continue;
      }

      const entry: IUploadFileEntry = {
        name: file.name,
        percentage: 0,
        errorMessage: "",
        success: false,
      };
      files.value.push(entry);

      try {
        const result = isTus
          ? await uploadFileTus(file, entry)
          : await uploadFileXhr(file, entry);

        if (result) {
          entry.success = true;
          entry.percentage = 100;
          uploaded.push(result);
          setTimeout(() => {
            files.value = files.value.filter((f) => toRaw(f) !== entry);
          }, 3000);
        }
      } catch (err: unknown) {
        const message = err instanceof Error ? err.message : "Upload failed";
        entry.errorMessage = message;
        errors.push(`${file.name}: ${message}`);
      }
    }

    return { uploaded, errors };
  }

  function clearErrors() {
    files.value = files.value.filter((f) => f.errorMessage === "");
  }

  function dismiss(entry: IUploadFileEntry) {
    files.value = files.value.filter((f) => f !== entry);
  }

  function dismissAll() {
    files.value = [];
  }

  return {
    files,
    uploadFiles,
    clearErrors,
    dismiss,
    dismissAll,
  };
}

export interface UploadedFileResult {
  name: string;
  size: number;
  url: string;
  mediaPath: string;
  filePath?: string;
  mime: string;
  isNew: boolean;
  attachedFileName: string;
  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  [key: string]: any;
}
