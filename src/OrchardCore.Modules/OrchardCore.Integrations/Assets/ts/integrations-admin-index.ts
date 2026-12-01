import initBulkSelectList from "@orchardcore/bloom/components/bulk-select-list";
import initListSearchFilter from "@orchardcore/bloom/components/list-search-filter";

const root = document.querySelector<HTMLElement>(".bulk-select-list");

if (root) {
    initBulkSelectList(root);
}

const searchBox = document.querySelector<HTMLInputElement>("#search-box");

if (searchBox) {
    initListSearchFilter(searchBox);
}

// Filters the providers of the "Add integration" dialog as the user types.
const providerSearch = document.querySelector<HTMLInputElement>("#integration-provider-search");

if (providerSearch) {
    providerSearch.addEventListener("input", () => {
        const term = providerSearch.value.trim().toLowerCase();

        document.querySelectorAll<HTMLElement>("[data-integration-provider]").forEach((provider) => {
            const text = provider.dataset.integrationProvider ?? "";
            provider.classList.toggle("d-none", term.length > 0 && !text.includes(term));
        });

        document.querySelectorAll<HTMLElement>("[data-integration-type]").forEach((type) => {
            const visible = type.querySelector("[data-integration-provider]:not(.d-none)") !== null;
            type.classList.toggle("d-none", !visible);
        });
    });
}

export {};
