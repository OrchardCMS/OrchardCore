
const textArea = document.getElementById("Json") as HTMLTextAreaElement | null;
const jsonSection = document.getElementById("json-import-section");
const fileSection = document.getElementById("file-import-section");

const methodInputs = document.querySelectorAll<HTMLInputElement>(
    'input[name="SelectedMethod"]',
);

if (textArea) {
    CodeMirror.fromTextArea(textArea, {
        autoRefresh: true,
        lineNumbers: true,
        styleActiveLine: true,
        matchBrackets: true,
        mode: { name: "javascript" },
    });
}

function updateImportMethod(): void {
    const selectedMethod = Array.from(methodInputs).find(
        (input) => input.checked,
    )?.value;

    const isFileImport = selectedMethod === "File";

    if (jsonSection) {
        jsonSection.hidden = isFileImport;
    }

    if (fileSection) {
        fileSection.hidden = !isFileImport;
    }
}

methodInputs.forEach((input) => {
    input.addEventListener("change", updateImportMethod);
});

updateImportMethod();

export {};
