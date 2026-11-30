const EscapeKey = "Escape";
const LargeScreenQuery = window.matchMedia("(min-width: 992px)");

const isVisible = (element: HTMLElement) =>
    !!(element.offsetWidth || element.offsetHeight || element.getClientRects().length);

// ---------------------------------------------------------------------------------------------------------------
// Search
// ---------------------------------------------------------------------------------------------------------------

const searchBox = document.querySelector<HTMLInputElement>("#search-box");

if (searchBox) {
    searchBox.addEventListener("keyup", (event) => {
        const search = searchBox.value.toLowerCase();
        const elementsToFilter = document.querySelectorAll<HTMLElement>("[data-filter-value]");

        if (event.key === EscapeKey || search === "") {
            searchBox.value = "";
            elementsToFilter.forEach((element) => {
                element.style.display = "";
            });

            document.getElementById("list-alert")?.classList.add("d-none");
        } else {
            elementsToFilter.forEach((element) => {
                const text = (element.dataset.filterValue ?? "").toLowerCase();
                const found = text.indexOf(search) > -1;

                element.style.display = found ? "" : "none";
            });

            const visible = Array.from(
                document.querySelectorAll<HTMLElement>(".recipe-group [data-filter-value]"),
            ).filter(isVisible);
            const listAlert = document.getElementById("list-alert");

            if (listAlert) {
                listAlert.classList.toggle("d-none", visible.length !== 0);
            }
        }
    });
}

// ---------------------------------------------------------------------------------------------------------------
// Details
// ---------------------------------------------------------------------------------------------------------------

const filterBar = document.getElementById("recipes-filter");
const layout = document.querySelector<HTMLElement>(".recipes-layout");
const detailsColumn = document.querySelector<HTMLElement>(".recipes-details-column");
const detailsPanel = document.getElementById("recipe-details");
const detailsTitle = document.getElementById("recipe-details-title");
const detailsBody = document.getElementById("recipe-details-body");
const text = layout?.dataset ?? {};

const detailsCache = new Map<string, string>();
let selectedKey: string | null = null;
let detailsRequest = 0;

function escapeHtml(value: string) {
    const element = document.createElement("span");
    element.textContent = value;

    return element.innerHTML;
}

function detailsButtonOf(key: string) {
    return Array.from(document.querySelectorAll<HTMLButtonElement>(".recipe-details-button")).find(
        (button) => button.dataset.recipeKey === key,
    );
}

// The row of the list holding an element: the rows are the elements carrying the key of their recipe.
function rowOf(element: Element | null | undefined) {
    return element?.closest<HTMLElement>(".recipe-group [data-filter-value][data-recipe-key]") ?? null;
}

function offcanvas() {
    return detailsPanel ? bootstrap.Offcanvas.getOrCreateInstance(detailsPanel) : null;
}

function updateStickyOffset() {
    // The card stays under the search bar, which sticks under the top bar.
    layout?.style.setProperty("--recipes-sticky-offset", `${filterBar?.offsetHeight ?? 0}px`);
}

async function openDetails(key: string) {
    const button = detailsButtonOf(key);

    if (!button || !detailsBody || !detailsTitle) {
        return;
    }

    if (selectedKey) {
        const previous = detailsButtonOf(selectedKey);
        previous?.setAttribute("aria-expanded", "false");
        rowOf(previous)?.classList.remove("recipe-row-selected");
    }

    selectedKey = key;
    button.setAttribute("aria-expanded", "true");
    rowOf(button)?.classList.add("recipe-row-selected");

    detailsTitle.textContent = button.textContent ?? "";
    detailsColumn?.classList.remove("d-lg-none");

    if (!LargeScreenQuery.matches) {
        offcanvas()?.show();
    }

    const request = ++detailsRequest;
    let html = detailsCache.get(key);

    if (html === undefined) {
        detailsBody.innerHTML = `<div class="d-flex align-items-center gap-2 text-body-secondary"><span class="spinner-border spinner-border-sm" aria-hidden="true"></span>${escapeHtml(text.loading ?? "")}</div>`;

        try {
            const response = await fetch(button.dataset.detailsUrl ?? "", {
                headers: { "X-Requested-With": "XMLHttpRequest" },
                credentials: "same-origin",
            });

            if (!response.ok) {
                throw new Error(response.statusText);
            }

            html = await response.text();
            detailsCache.set(key, html);
        } catch {
            if (request === detailsRequest) {
                detailsBody.innerHTML = `<div class="alert alert-danger mb-0" role="alert">${escapeHtml(text.loadError ?? "")}</div>`;
            }

            return;
        }
    }

    // A slower answer for a recipe that is no longer selected is ignored.
    if (request !== detailsRequest) {
        return;
    }

    detailsBody.innerHTML = html;
    detailsBody.scrollTop = 0;
}

function closeDetails() {
    if (!selectedKey) {
        return;
    }

    const button = detailsButtonOf(selectedKey);
    button?.setAttribute("aria-expanded", "false");
    rowOf(button)?.classList.remove("recipe-row-selected");

    selectedKey = null;
    detailsRequest++;
    detailsColumn?.classList.add("d-lg-none");
    offcanvas()?.hide();
    button?.focus();
}

document.addEventListener("click", (e) => {
    const target = e.target as HTMLElement | null;

    if (!target) {
        return;
    }

    const detailsButton = target.closest<HTMLElement>(".recipe-details-button");

    if (detailsButton) {
        const key = detailsButton.dataset.recipeKey ?? "";

        if (key === selectedKey && LargeScreenQuery.matches) {
            closeDetails();
        } else {
            openDetails(key);
        }

        return;
    }

    if (target.closest(".recipe-details-close")) {
        closeDetails();

        return;
    }

    const copyButton = target.closest<HTMLButtonElement>(".recipe-details-copy");

    if (copyButton) {
        navigator.clipboard?.writeText(copyButton.dataset.copyText ?? "").then(() => {
            const icon = copyButton.querySelector("i");
            icon?.classList.replace("fa-copy", "fa-check");
            copyButton.title = copyButton.dataset.copiedText ?? "";

            window.setTimeout(() => icon?.classList.replace("fa-check", "fa-copy"), 1500);
        });

        return;
    }

    // A click anywhere else on a row, but on its links, its buttons and its menus, opens its details too.
    const row = target.closest<HTMLElement>(".recipe-group [data-recipe-key]");

    if (row && !target.closest("a, button, input, label, .dropdown-menu")) {
        const key = row.dataset.recipeKey ?? "";

        if (key !== selectedKey) {
            openDetails(key);
        }
    }
});

detailsPanel?.addEventListener("keydown", (e) => {
    if (e.key === EscapeKey) {
        closeDetails();
    }
});

// The panel over the list on small screens can also be closed by its backdrop.
detailsPanel?.addEventListener("hidden.bs.offcanvas", () => {
    if (!LargeScreenQuery.matches && selectedKey) {
        closeDetails();
    }
});

window.addEventListener("resize", updateStickyOffset);
updateStickyOffset();
