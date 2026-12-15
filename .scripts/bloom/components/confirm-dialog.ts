// The admin confirmation modal, exposed as window.confirmDialog by the admin themes (TheAdmin, TheOldAdmin).
// Its texts come from the caller's options or from the clicked element's data-* attributes, which the browser hands
// back decoded: Razor's encoding of the attribute does not survive dataset. So the title, the message and the two
// button texts are set as text and never parsed as HTML, and the button classes keep CSS class tokens only.

type ConfirmDialogCallback = (response: boolean) => void;

export type ConfirmDialogOptions = {
    callback: ConfirmDialogCallback;
    [key: string]: string | ConfirmDialogCallback | undefined;
};

const classTokens = /^[A-Za-z0-9_-]+(?:\s+[A-Za-z0-9_-]+)*$/;

// The classes when they are CSS class tokens and nothing else, otherwise the fallback.
export const toButtonClasses = (value: unknown, fallback: string): string =>
    typeof value === "string" && classTokens.test(value.trim()) ? value.trim() : fallback;

const toText = (value: unknown): string => (value === undefined || value === null ? "" : String(value));

// The skeleton holds no caller text: every text is set below with textContent.
const skeleton = `<div id="confirmRemoveModal" class="modal" tabindex="-1" role="dialog">
    <div class="modal-dialog modal-dialog-centered" role="document">
        <div class="modal-content">
            <div class="modal-header">
                <h5 class="modal-title"></h5>
                <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Close"></button>
            </div>
            <div class="modal-body">
                <p></p>
            </div>
            <div class="modal-footer">
                <button id="modalCancelButton" type="button" class="btn" data-bs-dismiss="modal"></button>
                <button id="modalOkButton" type="button" class="btn"></button>
            </div>
        </div>
    </div>
</div>`;

export function confirmDialog({ callback, ...options }: ConfirmDialogOptions) {
    const defaultOptions: Record<string, string | undefined> = document.getElementById("confirmRemoveModalMetadata")?.dataset ?? {};
    const { title, message, okText, cancelText, okClass, cancelClass } = { ...defaultOptions, ...options };

    const wrapper = document.createElement("div");
    wrapper.innerHTML = skeleton;

    const modalElement = wrapper.firstElementChild as HTMLElement;
    const okButton = modalElement.querySelector<HTMLButtonElement>("#modalOkButton")!;
    const cancelButton = modalElement.querySelector<HTMLButtonElement>("#modalCancelButton")!;

    modalElement.querySelector(".modal-title")!.textContent = toText(title);
    const messageElement = modalElement.querySelector<HTMLElement>(".modal-body p")!;
    messageElement.textContent = toText(message);
    // A caller's line breaks show as line breaks, since a message is text, never markup (the Features page lists one
    // feature per line). Set through the style property, so a Content Security Policy without inline styles allows it.
    messageElement.style.whiteSpace = "pre-line";
    okButton.textContent = toText(okText);
    cancelButton.textContent = toText(cancelText);
    okButton.className = `btn ${toButtonClasses(okClass, toButtonClasses(defaultOptions.okClass, "btn-danger"))}`;
    cancelButton.className = `btn ${toButtonClasses(cancelClass, toButtonClasses(defaultOptions.cancelClass, "btn-secondary"))}`;

    document.body.appendChild(modalElement);

    const confirmModal = new bootstrap.Modal(modalElement, {
        backdrop: "static",
        keyboard: false,
    });

    confirmModal.show();

    modalElement.addEventListener("hidden.bs.modal", function () {
        modalElement.remove();
        confirmModal.dispose();
    });

    okButton.addEventListener("click", function () {
        callback(true);
        confirmModal.hide();
    });

    cancelButton.addEventListener("click", function () {
        callback(false);
        confirmModal.hide();
    });
}

export default confirmDialog;
