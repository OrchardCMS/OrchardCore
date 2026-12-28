import { initializeMenu } from "./sidebar";
import "./sidebarBreakpointDetector";
import "./actionBar";
import "./actionGroup";
import "./stickyActionBar";
import "./nestedDropdowns";
import "./contentWidth";
import "./invalidFields";

// Bootstrap is loaded as a shared global script resource (see ResourceManagementOptionsConfiguration.cs),
// not bundled here — this brings in its types only, with no runtime import/bundling.
declare const bootstrap: typeof import("bootstrap");

initializeMenu();

type ConfirmDialogCallback = (response: boolean) => void;

function confirmDialog({ callback, ...options }: { callback: ConfirmDialogCallback; [key: string]: string | ConfirmDialogCallback }) {
    const defaultOptions = document.getElementById("confirmRemoveModalMetadata")?.dataset ?? {};
    const { title, message, okText, cancelText, okClass, cancelClass } = { ...defaultOptions, ...options };

    // The dialog is built with DOM APIs, so that the texts, which can contain user provided values, are never parsed as HTML.
    const modalElement = createElement("div", "modal");
    modalElement.id = "confirmRemoveModal";
    modalElement.tabIndex = -1;
    modalElement.setAttribute("role", "dialog");

    const dialogElement = createElement("div", "modal-dialog modal-dialog-centered");
    dialogElement.setAttribute("role", "document");

    const contentElement = createElement("div", "modal-content");

    const headerElement = createElement("div", "modal-header");
    const titleElement = createElement("h5", "modal-title", title);
    const closeButton = createElement("button", "btn-close");
    closeButton.type = "button";
    closeButton.dataset.bsDismiss = "modal";
    closeButton.setAttribute("aria-label", "Close");
    headerElement.append(titleElement, closeButton);

    const bodyElement = createElement("div", "modal-body");
    const messageElement = createElement("p", undefined, message);
    // Keeps the line breaks of the message.
    messageElement.style.whiteSpace = "pre-line";
    bodyElement.append(messageElement);

    const footerElement = createElement("div", "modal-footer");
    const cancelButton = createElement("button", "btn", cancelText);
    cancelButton.id = "modalCancelButton";
    cancelButton.type = "button";
    cancelButton.dataset.bsDismiss = "modal";
    addClasses(cancelButton, cancelClass);
    const okButton = createElement("button", "btn", okText);
    okButton.id = "modalOkButton";
    okButton.type = "button";
    addClasses(okButton, okClass);
    footerElement.append(cancelButton, okButton);

    contentElement.append(headerElement, bodyElement, footerElement);
    dialogElement.append(contentElement);
    modalElement.append(dialogElement);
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

function createElement<K extends keyof HTMLElementTagNameMap>(tagName: K, classNames?: string, text?: unknown): HTMLElementTagNameMap[K] {
    const element = document.createElement(tagName);

    addClasses(element, classNames);

    if (typeof text === "string") {
        element.textContent = text;
    }

    return element;
}

function addClasses(element: HTMLElement, classNames: unknown) {
    if (typeof classNames !== "string") {
        return;
    }

    const tokens = classNames.split(/\s+/).filter((token) => token.length > 0);

    if (tokens.length > 0) {
        element.classList.add(...tokens);
    }
}

(function () {
    // Prevents page flickering while downloading css
    document.addEventListener("DOMContentLoaded", () => {
        document.body.classList.remove("preload");
    });
})();

document.addEventListener("DOMContentLoaded", () => {
    document.body.addEventListener("click", (event) => {
        const _this = (event.target as Element)?.closest<HTMLElement>('[data-url-af~="RemoveUrl"], a[itemprop~="RemoveUrl"]');
        if (!_this) {
            return;
        }

        if (_this.matches('a[itemprop~="UnsafeUrl"]')) {
            console.warn("Please use data-url-af instead of itemprop attribute for confirm modals. Using itemprop will eventually become deprecated.");
        }
        // don't show the confirm dialog if the link is also UnsafeUrl, as it will already be handled below.
        if (_this.matches('[data-url-af~="UnsafeUrl"], a[itemprop~="UnsafeUrl"]')) {
            event.preventDefault();
            return;
        }

        event.preventDefault();
        confirmDialog({
            ..._this.dataset,
            callback: function (resp: boolean) {
                if (resp) {
                    const url = _this.getAttribute("href");
                    if (url == null) {
                        const form = _this.closest("form");
                        if (form) {
                            // This line is required in case we used the FormValueRequiredAttribute
                            const input = document.createElement("input");
                            input.type = "hidden";
                            input.name = _this.getAttribute("name") ?? "";
                            input.value = _this.getAttribute("value") ?? "";
                            form.appendChild(input);
                            form.submit();
                        }
                    } else {
                        window.location.href = url;
                    }
                }
            },
        });
    });
});

document.addEventListener("DOMContentLoaded", () => {
    const magicToken = document.querySelector<HTMLInputElement>("input[name=__RequestVerificationToken]");
    if (magicToken) {
        document.body.addEventListener("click", (event) => {
            const _this = (event.target as Element)?.closest<HTMLElement>('a[data-url-af~="UnsafeUrl"], a[itemprop~="UnsafeUrl"]');
            if (!_this) {
                return;
            }

            if (_this.matches('a[itemprop~="UnsafeUrl"]')) {
                console.warn("Please use data-url-af instead of itemprop attribute for confirm modals. Using itemprop will eventually become deprecated.");
            }
            const hrefParts = _this.getAttribute("href")?.split("?");

            if (hrefParts == undefined) {
                event.preventDefault();
                return;
            }

            event.preventDefault();

            const form = document.createElement("form");
            form.action = hrefParts[0];
            form.method = "POST";
            form.appendChild(magicToken.cloneNode(true) as HTMLInputElement);
            if (hrefParts.length > 1) {
                const queryParts = hrefParts[1].split("&");
                for (let i = 0; i < queryParts.length; i++) {
                    const queryPartKVP = queryParts[i].split("=");
                    //trusting hrefs in the page here
                    const input = document.createElement("input");
                    input.type = "hidden";
                    input.name = decodeURIComponent(queryPartKVP[0]);
                    input.value = decodeURIComponent(queryPartKVP[1]);
                    form.appendChild(input);
                }
            }

            form.style.position = "absolute";
            form.style.left = "-9999em";
            document.body.appendChild(form);

            const unsafeUrlPrompt = _this.dataset.unsafeUrl;

            if (unsafeUrlPrompt && unsafeUrlPrompt.length > 0) {
                confirmDialog({
                    ..._this.dataset,
                    callback: function (resp: boolean) {
                        if (resp) {
                            form.submit();
                        }
                    },
                });

                return;
            }

            if (_this.matches('[data-url-af~="RemoveUrl"], a[itemprop~="RemoveUrl"]')) {
                confirmDialog({
                    ..._this.dataset,
                    callback: function (resp: boolean) {
                        if (resp) {
                            form.submit();
                        }
                    },
                });

                return;
            }

            form.submit();
        });
    }
});

(function () {
    // Tooltips
    const tooltipTriggerList = Array.from(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
    tooltipTriggerList.map(function (tooltipTriggerEl) {
        return new bootstrap.Tooltip(tooltipTriggerEl);
    });
})();

//Prevent multi submissions on forms
document.body.addEventListener("submit", (event) => {
    const form = (event.target as Element)?.closest<HTMLFormElement>("form.no-multisubmit");
    if (!form) {
        return;
    }

    const submittingClass = "submitting";

    if (form.classList.contains(submittingClass)) {
        event.preventDefault();
        return;
    }

    form.classList.add(submittingClass);

    // safety-nest in case the form didn't refresh the page
    setTimeout(function () {
        form.classList.remove(submittingClass);
    }, 5000);
});

declare global {
    interface Window {
        confirmDialog: typeof confirmDialog;
    }
}

window.confirmDialog = confirmDialog;

export { confirmDialog };
