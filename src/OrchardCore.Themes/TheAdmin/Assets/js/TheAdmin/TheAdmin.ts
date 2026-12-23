import "./menu";
import "./resizeDetector";
///<reference path="@types/bootstrap/index.d.ts" />

function confirmDialog({ callback, ...options }: { callback: (response: boolean) => void; [key: string]: any }) {
    const defaultOptions = $("#confirmRemoveModalMetadata").data();
    const { title, message, okText, cancelText, okClass, cancelClass } = $.extend({}, defaultOptions, options);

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
    closeButton.setAttribute("data-bs-dismiss", "modal");
    closeButton.setAttribute("aria-label", "Close");
    headerElement.append(titleElement, closeButton);

    const bodyElement = createElement("div", "modal-body");
    const messageElement = createElement("p", undefined, message);
    // Keeps the line breaks of the message.
    messageElement.style.whiteSpace = "pre-line";
    bodyElement.append(messageElement);

    const footerElement = createElement("div", "modal-footer");
    const okButton = createElement("button", "btn", okText);
    okButton.id = "modalOkButton";
    okButton.type = "button";
    addClasses(okButton, okClass);
    const cancelButton = createElement("button", "btn", cancelText);
    cancelButton.id = "modalCancelButton";
    cancelButton.type = "button";
    cancelButton.setAttribute("data-bs-dismiss", "modal");
    addClasses(cancelButton, cancelClass);
    footerElement.append(okButton, cancelButton);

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

    // jQuery's data() converts values such as "1" or "true", so the text isn't always a string.
    if (text !== undefined && text !== null) {
        element.textContent = String(text);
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

$(function () {
    $("body").on("click", '[data-url-af~="RemoveUrl"], a[itemprop~="RemoveUrl"]', function () {
        const _this = $(this);
        if (_this.filter('a[itemprop~="UnsafeUrl"]').length == 1) {
            console.warn("Please use data-url-af instead of itemprop attribute for confirm modals. Using itemprop will eventually become deprecated.");
        }
        // don't show the confirm dialog if the link is also UnsafeUrl, as it will already be handled below.
        if (_this.filter('[data-url-af~="UnsafeUrl"], a[itemprop~="UnsafeUrl"]').length == 1) {
            return false;
        }
        confirmDialog({
            ..._this.data(),
            callback: function (resp: any) {
                if (resp) {
                    const url = _this.attr("href");
                    if (url == undefined) {
                        let form = _this.parents("form");
                        // This line is reuired in case we used the FormValueRequiredAttribute
                        form.append($('<input type="hidden" name="' + _this.attr("name") + '" value="' + _this.attr("value") + '" />'));
                        form.submit();
                    } else {
                        window.location.href = url;
                    }
                }
            },
        });

        return false;
    });
});

$(function () {
    const magicToken = $("input[name=__RequestVerificationToken]").first();
    if (magicToken) {
        $("body").on("click", 'a[data-url-af~="UnsafeUrl"], a[itemprop~="UnsafeUrl"]', function () {
            const _this = $(this);
            if (_this.filter('a[itemprop~="UnsafeUrl"]').length == 1) {
                console.warn("Please use data-url-af instead of itemprop attribute for confirm modals. Using itemprop will eventually become deprecated.");
            }
            const hrefParts = _this.attr("href")?.split("?");

            if (hrefParts == undefined) {
                return false;
            }

            let form = $('<form action="' + hrefParts[0] + '" method="POST" />');
            form.append(magicToken.clone());
            if (hrefParts.length > 1) {
                const queryParts = hrefParts[1].split("&");
                for (let i = 0; i < queryParts.length; i++) {
                    const queryPartKVP = queryParts[i].split("=");
                    //trusting hrefs in the page here
                    form.append($('<input type="hidden" name="' + decodeURIComponent(queryPartKVP[0]) + '" value="' + decodeURIComponent(queryPartKVP[1]) + '" />'));
                }
            }

            form.css({ position: "absolute", left: "-9999em" });
            $("body").append(form);

            const unsafeUrlPrompt = _this.data("unsafe-url");

            if (unsafeUrlPrompt && unsafeUrlPrompt.length > 0) {
                confirmDialog({
                    ..._this.data(),
                    callback: function (resp: any) {
                        if (resp) {
                            form.submit();
                        }
                    },
                });

                return false;
            }

            if (_this.filter('[data-url-af~="RemoveUrl"], a[itemprop~="RemoveUrl"]').length == 1) {
                confirmDialog({
                    ..._this.data(),
                    callback: function (resp: any) {
                        if (resp) {
                            form.submit();
                        }
                    },
                });

                return false;
            }

            form.submit();
            return false;
        });
    }
});

(function () {
    // Tooltips
    const tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
    tooltipTriggerList.map(function (tooltipTriggerEl) {
        return new bootstrap.Tooltip(tooltipTriggerEl);
    });
})();

//Prevent multi submissions on forms
$("body").on("submit", "form.no-multisubmit", function (e) {
    const submittingClass = "submitting";
    const form = $(this);

    if (form.hasClass(submittingClass)) {
        e.preventDefault();
        return;
    }

    form.addClass(submittingClass);

    // safety-nest in case the form didn't refresh the page
    setTimeout(function () {
        form.removeClass(submittingClass);
    }, 5000);
});

declare global {
    interface Window {
        confirmDialog: typeof confirmDialog;
    }
}

window.confirmDialog = confirmDialog;

export { confirmDialog };
