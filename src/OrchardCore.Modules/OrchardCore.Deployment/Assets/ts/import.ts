type RefreshableCodeMirrorEditor = CodeMirrorEditor & { refresh?: () => void };

const textArea = document.getElementById("Json") as HTMLTextAreaElement | null;
let editor: RefreshableCodeMirrorEditor | null = null;

if (textArea) {
    editor = CodeMirror.fromTextArea(textArea, {
        autoRefresh: true,
        lineNumbers: true,
        styleActiveLine: true,
        matchBrackets: true,
        mode: { name: "javascript" },
    }) as RefreshableCodeMirrorEditor;
}

const sourceGroup = document.getElementById("Source");

if (sourceGroup) {
    const jsonValue = sourceGroup.dataset.jsonValue;
    const fileValue = sourceGroup.dataset.fileValue;
    const jsonGroup = sourceGroup.dataset.jsonGroupId ? document.getElementById(sourceGroup.dataset.jsonGroupId) : null;
    const fileGroup = sourceGroup.dataset.fileGroupId ? document.getElementById(sourceGroup.dataset.fileGroupId) : null;
    const sourceRadios = sourceGroup.querySelectorAll<HTMLInputElement>('input[type="radio"]');

    if (jsonValue && fileValue) {
        const syncVisibility = () => {
            const selected = Array.from(sourceRadios).find((radio) => radio.checked)?.value;
            const showJson = selected === jsonValue;
            const showFile = selected === fileValue;

            jsonGroup?.classList.toggle("d-none", !showJson);
            fileGroup?.classList.toggle("d-none", !showFile);

            if (showJson) {
                editor?.refresh?.();
            }
        };

        sourceRadios.forEach((radio) => {
            radio.addEventListener("change", syncVisibility);
        });

        syncVisibility();
    }
}

export {};
