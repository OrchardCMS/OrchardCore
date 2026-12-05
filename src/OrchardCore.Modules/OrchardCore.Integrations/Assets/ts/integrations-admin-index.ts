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

// The type filter of the list, at the end of its toolbar, reloads the list.
const submitFilterButton = document.querySelector<HTMLElement>("[name='submit.Filter']");
const typeFilter = document.querySelector<HTMLSelectElement>("#integration-type-filter");

let filterSubmitted = false;

const submitFilter = () => {
    // The select picker raises both its own event and the change event of the select.
    if (!filterSubmitted) {
        filterSubmitted = true;
        submitFilterButton?.click();
    }
};

typeFilter?.addEventListener("changed.bs.select", submitFilter);
typeFilter?.addEventListener("change", submitFilter);

// Filters the providers of the "Add integration" dialog by type and by the search terms.
const addIntegrationModal = document.getElementById("modalAddIntegration");
const providerSearch = document.querySelector<HTMLInputElement>("#integration-provider-search");
const typeFilters = document.getElementById("integration-type-filters");
const emptyMessage = document.getElementById("integration-provider-empty");

const getSelectedType = () =>
    typeFilters?.querySelector<HTMLElement>("[data-integration-type-filter].active")?.dataset.integrationTypeFilter ?? "all";

const selectType = (type: string) => {
    typeFilters?.querySelectorAll<HTMLElement>("[data-integration-type-filter]").forEach((link) => {
        const active = link.dataset.integrationTypeFilter === type;
        link.classList.toggle("active", active);
        link.setAttribute("aria-pressed", String(active));
    });
};

const filterProviders = () => {
    const term = providerSearch?.value.trim().toLowerCase() ?? "";
    const selectedType = getSelectedType();
    let anyVisible = false;

    document.querySelectorAll<HTMLElement>("[data-integration-type]").forEach((group) => {
        const matchesType = selectedType === "all" || group.dataset.integrationType === selectedType;

        group.querySelectorAll<HTMLElement>("[data-integration-provider]").forEach((provider) => {
            const text = provider.dataset.integrationProvider ?? "";
            provider.classList.toggle("d-none", !matchesType || (term.length > 0 && !text.includes(term)));
        });

        const visible = group.querySelector("[data-integration-provider]:not(.d-none)") !== null;
        group.classList.toggle("d-none", !visible);
        anyVisible ||= visible;
    });

    emptyMessage?.classList.toggle("d-none", anyVisible);
};

providerSearch?.addEventListener("input", filterProviders);

typeFilters?.addEventListener("click", (event) => {
    const link = (event.target as HTMLElement).closest<HTMLElement>("[data-integration-type-filter]");

    if (!link) {
        return;
    }

    selectType(link.dataset.integrationTypeFilter ?? "all");
    filterProviders();
});

addIntegrationModal?.addEventListener("shown.bs.modal", () => providerSearch?.focus());

// The dialog shows every provider again when it is opened another time.
addIntegrationModal?.addEventListener("hidden.bs.modal", () => {
    if (providerSearch) {
        providerSearch.value = "";
    }

    selectType("all");
    filterProviders();
});

export {};
