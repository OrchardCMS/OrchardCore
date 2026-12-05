export type MediaPickerConfig = {
    translations: string;
    basePath: string;
    uploadFilesUrl: string;
    allowedExtensions?: string;
    /** Maximum upload size in bytes; defaults to the rendered picker configuration. */
    maxFileSize?: number;
    allowMultiple?: boolean;
    maxUploadChunkSize?: number;
};

export type MediaPickerFile = {
    name?: string;
    url?: string;
    filePath?: string;
};

type OpenMediaPickerFn = (
    mediaAppTranslations: string,
    basePath: string,
    uploadFilesUrl: string,
    allowedExtensions?: string,
    allowMultiple?: boolean,
    maxFileSize?: number,
) => Promise<{ mediaPath?: string; name?: string; url?: string }[]>;

/** A file uploaded to the Media library by {@link uploadMediaFile}. */
export type UploadedMediaFile = {
    filePath: string;
    url: string;
    name: string;
};

/** The options of {@link uploadMediaFile}. */
export type UploadMediaFileOptions = {
    /** Called as the file is sent, with the bytes sent and the bytes to send. */
    onProgress?: (bytesUploaded: number, bytesTotal: number) => void;
};

type UploadMediaFileFn = (file: File, folder: string, options?: UploadMediaFileOptions) => Promise<UploadedMediaFile>;

type MediaPickerConfigElement = HTMLElement & {
    __openMediaPicker?: OpenMediaPickerFn;
    __uploadMediaFile?: UploadMediaFileFn;
};

function findUploadConfigElement(): MediaPickerConfigElement | undefined {
    return Array.from(document.querySelectorAll<MediaPickerConfigElement>('[data-media-picker-config]'))
        .find((el) => typeof el.__uploadMediaFile === 'function');
}

/**
 * Whether the media-picker module is loaded and can upload files, which is checked again before every upload
 * since the module is loaded after the editors.
 */
export function isMediaUploadAvailable(): boolean {
    return findUploadConfigElement() !== undefined;
}

/**
 * Uploads one file to a folder of the Media library through the media-picker module, which shows its progress in the
 * upload toast of the page. Rejects when the module isn't loaded, or when the upload fails.
 */
export async function uploadMediaFile(
    file: File,
    folder: string,
    options?: UploadMediaFileOptions,
): Promise<UploadedMediaFile> {
    const el = findUploadConfigElement();

    if (!el?.__uploadMediaFile) {
        throw new Error('The Media library is not available.');
    }

    return el.__uploadMediaFile(file, folder, options);
}

export async function openMediaPicker(config: MediaPickerConfig): Promise<MediaPickerFile[]> {
    const el = document.querySelector<MediaPickerConfigElement>('[data-media-picker-config]');

    // The media-picker module (media-picker2.js) registers openMediaPicker on this
    // element when it loads, so we can call it directly without a dynamic import.
    if (typeof el?.__openMediaPicker !== 'function') {
        return [];
    }

    const items = await el.__openMediaPicker(
        config.translations,
        config.basePath,
        config.uploadFilesUrl,
        config.allowedExtensions ?? '',
        config.allowMultiple ?? true,
        config.maxFileSize,
    );

    return items.map((item) => ({
        name: item.name,
        url: item.url,
        filePath: item.mediaPath,
    }));
}
