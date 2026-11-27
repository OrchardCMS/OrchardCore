export {};

import registerTrumbowygMediaPaste from '@orchardcore/bloom/components/trumbowyg-media-paste';
import { isMediaUploadAvailable, openMediaPicker, uploadMediaFile } from 'orchardcore-media-gallery/src/picker-api';

type MediaPickerFile = {
    name?: string;
    url?: string;
};

type MediaPickerConfig = {
    translations?: string;
    basePath?: string;
    uploadFilesUrl?: string;
    allowedExtensions?: string;
    maxUploadChunkSize?: number;
};

type TrumbowygEditable = {
    0?: HTMLElement;
};

type TrumbowygRange = {
    deleteContents: () => void;
    insertNode: (node: Node) => void;
};

type TrumbowygInstance = {
    saveRange: () => void;
    restoreRange: () => void;
    range: TrumbowygRange;
    syncCode: () => void;
    addBtnDef: (name: string, definition: { fn: () => Promise<boolean> }) => void;
    $c?: TrumbowygEditable;
};

type TrumbowygStatic = {
    langs?: Record<string, { insertImage?: string }>;
    plugins?: Record<string, { init: (trumbowyg: TrumbowygInstance) => void }>;
};

interface MediaPickerWindow extends Window {
    jQuery?: {
        trumbowyg?: TrumbowygStatic;
    };
}

async function openMediaPickerDialog(): Promise<MediaPickerFile[]> {
    const el = document.querySelector<HTMLElement>('[data-media-picker-config]');
    const config: MediaPickerConfig = {
        translations: el?.dataset.translations ?? '{}',
        basePath: el?.dataset.basePath ?? '/',
        uploadFilesUrl: el?.dataset.uploadFilesUrl ?? '/api/media/Upload',
    };

    return openMediaPicker({
        translations: config.translations ?? '{}',
        basePath: config.basePath ?? '/',
        uploadFilesUrl: config.uploadFilesUrl ?? '/api/media/Upload',
        allowedExtensions: config.allowedExtensions ?? '',
        allowMultiple: true,
        maxUploadChunkSize: config.maxUploadChunkSize ?? 0,
    });
}

function triggerEditorChange(trumbowyg: TrumbowygInstance): void {
    const editable = trumbowyg.$c?.[0];
    if (!editable) {
        return;
    }

    editable.dispatchEvent(new Event('tbwchange', { bubbles: true }));
    editable.focus();
}

const trumbowyg = (window as MediaPickerWindow).jQuery?.trumbowyg;

if (trumbowyg) {
    // Uploads the images pasted in the editors whose paste mode is Media, see the paste settings of the editors.
    registerTrumbowygMediaPaste({ isAvailable: isMediaUploadAvailable, upload: uploadMediaFile });

    trumbowyg.langs ??= {};
    trumbowyg.langs.en = {
        ...trumbowyg.langs.en,
        insertImage: 'Insert Media',
    };

    trumbowyg.plugins ??= {};
    trumbowyg.plugins.insertImage = {
        init(editor: TrumbowygInstance): void {
            editor.addBtnDef('insertImage', {
                fn: async (): Promise<boolean> => {
                    editor.saveRange();

                    const selectedFiles = await openMediaPickerDialog();
                    if (!selectedFiles?.length) {
                        return false;
                    }

                    editor.restoreRange();
                    editor.range.deleteContents();
                    window.dispatchEvent(new Event('scroll'));

                    for (const selectedFile of selectedFiles) {
                        const img = document.createElement('img');
                        img.src = selectedFile.url ?? '';
                        img.alt = selectedFile.name ?? '';
                        editor.range.insertNode(img);
                    }

                    editor.syncCode();
                    triggerEditorChange(editor);

                    return true;
                },
            });
        },
    };
}
