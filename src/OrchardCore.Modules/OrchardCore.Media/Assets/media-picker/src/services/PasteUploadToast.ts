import { createApp, h, reactive, ref, toRaw } from "vue";
import UploadList from "../components/UploadList.vue";
import type { IUploadFileEntry } from "./FieldUploadService";
import { getTranslations, setTranslations } from "@bloom/helpers/localizations";

// The upload toast of the media fields, shown for the files uploaded by the editors (the images pasted in the HTML and
// Markdown editors). One toast is mounted on the page, the first time a file is uploaded, and lists the uploads of all
// the editors.

const files = ref<IUploadFileEntry[]>([]);
let mounted = false;

/** How long a successful upload stays in the toast, as the uploads of the media fields. */
export const SuccessDisplayTime = 3000;

// The toast uses the "media-field" localizations, the editors render the "media-gallery" ones, which have the same
// texts under other keys.
function setToastTranslations(galleryTranslations: string | undefined) {
  let gallery: Record<string, string> = {};
  try {
    gallery = JSON.parse(galleryTranslations || "{}");
  } catch {
    // The default texts are used.
  }

  const current = getTranslations();
  setTranslations({
    uploads: gallery.Uploads || current.uploads || "Uploads",
    errors: gallery.Errors || current.errors || "Errors",
    clearErrors: gallery.ClearErrors || current.clearErrors || "Clear Errors",
  });
}

function mountToast(galleryTranslations: string | undefined) {
  if (mounted) {
    return;
  }

  mounted = true;
  setToastTranslations(galleryTranslations);

  const host = document.createElement("div");
  host.className = "media-paste-upload-toast";
  document.body.appendChild(host);

  createApp({
    render: () =>
      h(UploadList, {
        files: files.value,
        onClearErrors: () => {
          files.value = files.value.filter((f) => f.errorMessage === "");
        },
        onDismiss: (entry: IUploadFileEntry) => {
          files.value = files.value.filter((f) => toRaw(f) !== toRaw(entry));
        },
        onDismissAll: () => {
          files.value = [];
        },
      }),
  }).mount(host);
}

/**
 * Shows the progress of an upload in the upload toast, mounted on the page the first time.
 *
 * @param file The file uploaded.
 * @param upload Uploads the file, reporting its progress to the given callback.
 * @param galleryTranslations The JSON of the "media-gallery" localizations, which localize the toast.
 * @returns The result of the upload, which is also rejected when the upload fails.
 */
export async function trackUpload<T>(
  file: File,
  upload: (onProgress: (bytesUploaded: number, bytesTotal: number) => void) => Promise<T>,
  galleryTranslations?: string,
): Promise<T> {
  mountToast(galleryTranslations);

  const entry = reactive<IUploadFileEntry>({ name: file.name, percentage: 0, errorMessage: "", success: false });
  files.value.push(entry);

  try {
    const result = await upload((bytesUploaded, bytesTotal) => {
      entry.percentage = bytesTotal > 0 ? Math.round((bytesUploaded / bytesTotal) * 100) : 0;
    });

    entry.success = true;
    entry.percentage = 100;
    setTimeout(() => {
      files.value = files.value.filter((f) => toRaw(f) !== toRaw(entry));
    }, SuccessDisplayTime);

    return result;
  } catch (error) {
    entry.errorMessage = (error instanceof Error ? error.message : String(error)) || "Upload failed";
    throw error;
  }
}

