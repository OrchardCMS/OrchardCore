const setCollapse = (element: Element | null, action: "show" | "hide") => {
    if (element) {
        bootstrap.Collapse.getOrCreateInstance(element, { toggle: false })[action]();
    }
};

const responseModeElement = document.querySelector<HTMLSelectElement>(".openid-response-mode");
const useCodeFlowElement = document.querySelector<HTMLInputElement>(".openid-use-code-flow");
const useCodeIdTokenFlowElement = document.querySelector<HTMLInputElement>(".openid-use-code-id-token-flow");
const useCodeTokenFlowElement = document.querySelector<HTMLInputElement>(".openid-use-code-token-flow");
const useCodeIdTokenTokenFlowElement = document.querySelector<HTMLInputElement>(
    ".openid-use-code-id-token-token-flow",
);
const storeExternalTokensElement = document.querySelector<HTMLInputElement>(".openid-store-external-tokens");
const clientSecretElement = document.querySelector<HTMLElement>(".openid-client-secret");
const queryOptionElement = document.querySelector<HTMLOptionElement>(".openid-response-mode-query");

const refreshFlows = () => {
    if (!useCodeFlowElement || !responseModeElement || !queryOptionElement) {
        return;
    }

    if (useCodeFlowElement.checked) {
        queryOptionElement.disabled = false;
    } else {
        queryOptionElement.disabled = true;
        responseModeElement.value = responseModeElement.dataset.formPostValue ?? "";
    }

    const showSecret =
        useCodeFlowElement.checked ||
        (useCodeIdTokenFlowElement?.checked ?? false) ||
        (useCodeIdTokenTokenFlowElement?.checked ?? false) ||
        (useCodeTokenFlowElement?.checked ?? false);

    const clientSecretContainer = clientSecretElement?.closest(".collapse") ?? null;

    setCollapse(clientSecretContainer, showSecret ? "show" : "hide");
};

refreshFlows();

document
    .querySelectorAll<HTMLInputElement | HTMLSelectElement>(
        ".openid-response-mode, .openid-use-code-flow, .openid-use-code-id-token-flow, .openid-use-code-token-flow, .openid-use-code-id-token-token-flow, .openid-use-id-token-flow, .openid-use-id-token-token-flow",
    )
    .forEach((element) => {
        element.addEventListener("change", function (this: HTMLInputElement | HTMLSelectElement) {
            const isResponseMode = this === responseModeElement;
            const survivor = isResponseMode ? useCodeFlowElement : this;

            document.querySelectorAll<HTMLInputElement>('input[type="checkbox"]').forEach((checkbox) => {
                if (checkbox !== survivor && checkbox !== storeExternalTokensElement) {
                    checkbox.checked = false;
                }
            });

            refreshFlows();
        });
    });

// The advanced parameters: rows named like "Prefix.Parameters[0].Name", added from a template whose index is
// "__index__", and renumbered after a row is removed so the indexes stay contiguous for the model binder.
const renumberParameters = (list: HTMLElement) => {
    const prefix = list.dataset.prefix ?? "";
    const pattern = /\[(\d+|__index__)\]/;

    list.querySelectorAll<HTMLElement>(".openid-parameters-rows > .openid-parameter").forEach((row, index) => {
        row.querySelectorAll<HTMLInputElement>("input[name]").forEach((input) => {
            input.name = prefix + input.name.substring(prefix.length).replace(pattern, "[" + index + "]");
        });
    });
};

document.querySelectorAll<HTMLElement>(".openid-parameters").forEach((list) => {
    const template = list.querySelector<HTMLTemplateElement>(".openid-parameters-template");
    const rows = list.querySelector<HTMLElement>(".openid-parameters-rows");

    list.querySelector(".openid-parameters-add")?.addEventListener("click", () => {
        if (!template || !rows) {
            return;
        }

        rows.appendChild(template.content.cloneNode(true));
        renumberParameters(list);
        rows.querySelector<HTMLInputElement>(".openid-parameter:last-child input")?.focus();
    });

    list.addEventListener("click", (event) => {
        const remove = (event.target as Element).closest(".openid-parameter-remove");

        if (remove) {
            remove.closest(".openid-parameter")?.remove();
            renumberParameters(list);
        }
    });
});
