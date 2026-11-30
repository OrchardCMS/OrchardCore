// confirmDialog is a global defined by TheAdmin's own script, loaded on every admin page.
declare const confirmDialog: (options: Record<string, unknown> & { callback: (response: boolean) => void }) => void;

const EscapeKey = "Escape";
const LargeScreenQuery = window.matchMedia("(min-width: 992px)");

const searchBox = document.getElementById("search-box") as HTMLInputElement | null;
const filterForm = document.getElementById("features-filter");
const form = document.getElementById("features-form") as HTMLFormElement | null;
const layout = document.querySelector<HTMLElement>(".features-layout");
const featureGroups = Array.from(document.querySelectorAll<HTMLElement>(".feature-group"));
const featureItems = featureGroups.flatMap((featureGroup) =>
    Array.from(featureGroup.querySelectorAll<HTMLElement>("[data-filter-value]")),
);
const visibilityFilter = document.getElementById("visibility-filter") as HTMLSelectElement | null;
const statusFilter = document.getElementById("status-filter") as HTMLSelectElement | null;
const listAlert = document.getElementById("list-alert");
const featuresSummary = document.getElementById("list-summary");

const changesContainer = document.getElementById("features-changes");
const pendingSummary = document.getElementById("features-pending-summary");
const saveButton = document.getElementById("features-save") as HTMLButtonElement | null;
const discardButton = document.getElementById("features-discard") as HTMLButtonElement | null;

const detailsColumn = document.querySelector<HTMLElement>(".features-details-column");
const detailsPanel = document.getElementById("feature-details");
const detailsTitle = document.getElementById("feature-details-title");
const detailsBody = document.getElementById("feature-details-body");

const text = form?.dataset ?? {};

// ---------------------------------------------------------------------------------------------------------------
// Filters
// ---------------------------------------------------------------------------------------------------------------

function isVisible(element: Element) {
    return !element.classList.contains("d-none");
}

function refreshVisibleItemClasses() {
    featureGroups.forEach((featureGroup) => {
        const items = Array.from(featureGroup.querySelectorAll<HTMLElement>("[data-filter-value]"));
        const visibleItems = items.filter((item) => isVisible(item));

        items.forEach((item) => item.classList.remove("last-child-visible"));

        if (visibleItems.length > 0) {
            visibleItems[visibleItems.length - 1].classList.add("last-child-visible");
        }
    });
}

function applyFilters() {
    const search = (searchBox?.value ?? "").trim().toLowerCase();
    const selectedVisibilityAttributes = Array.from(visibilityFilter?.selectedOptions ?? []).map(
        (opt) => opt.dataset.listFilterAttribute,
    );
    const hideOnDemandFeatures = selectedVisibilityAttributes.includes("data-is-on-demand");
    const hideAlwaysEnabledFeatures = selectedVisibilityAttributes.includes("data-is-always-enabled");
    const selectedStatus = statusFilter?.value ?? "";

    featureItems.forEach((featureItem) => {
        const searchText = (featureItem.dataset.filterValue ?? "").toLowerCase();
        const isOnDemandFeature = featureItem.dataset.isOnDemand === "true";
        const isAlwaysEnabledFeature = featureItem.dataset.isAlwaysEnabled === "true";
        const isEnabledFeature = featureItem.dataset.isEnabled === "true";
        const matchesSearch = search === "" || searchText.includes(search);
        const shouldHideForOnDemandFilter = hideOnDemandFeatures && isOnDemandFeature;
        const shouldHideForAlwaysEnabledFilter = hideAlwaysEnabledFeatures && isAlwaysEnabledFeature;
        const matchesStatus =
            selectedStatus === "" ||
            (selectedStatus === "true" && isEnabledFeature) ||
            (selectedStatus === "false" && !isEnabledFeature);

        featureItem.classList.toggle(
            "d-none",
            !matchesSearch || shouldHideForOnDemandFilter || shouldHideForAlwaysEnabledFilter || !matchesStatus,
        );
    });

    featureGroups.forEach((featureGroup) => {
        const hasVisibleFeatures = featureGroup.querySelector("[data-filter-value]:not(.d-none)") !== null;

        featureGroup.classList.toggle("d-none", !hasVisibleFeatures);
    });

    refreshVisibleItemClasses();

    // The switch of a category only acts on its visible rows.
    renderGroupSwitches();

    const visibleFeatureCount = featureItems.filter((featureItem) => isVisible(featureItem)).length;

    listAlert?.classList.toggle("d-none", visibleFeatureCount > 0);

    if (featuresSummary) {
        const summaryText = featuresSummary.dataset.summaryText ?? "";
        const totalFeatureCount = featuresSummary.dataset.totalCount ?? "0";
        featuresSummary.textContent = summaryText
            .replace("__VISIBLE__", visibleFeatureCount.toString())
            .replace("__TOTAL__", totalFeatureCount);
    }
}

searchBox?.addEventListener("keydown", (e) => {
    if (e.key === EscapeKey) {
        searchBox.value = "";
        applyFilters();
        e.preventDefault();
        return;
    }

    if (e.key === "Enter") {
        e.preventDefault();
    }
});

searchBox?.addEventListener("input", applyFilters);
searchBox?.addEventListener("search", applyFilters);

filterForm?.addEventListener("submit", (e) => {
    e.preventDefault();
    applyFilters();
});

document.querySelectorAll<HTMLElement>(".selectpicker.nosubmit").forEach((element) => {
    element.addEventListener("changed.bs.select", applyFilters);
});

// ---------------------------------------------------------------------------------------------------------------
// Switches
//
// The switches show the state of every feature once the changes are saved. A change is only kept for the switches
// the user turned (the explicit changes); the features they turn on or off with them, their dependencies when one
// is enabled and the features depending on it when one is disabled, follow, as the server applies them the same way.
// ---------------------------------------------------------------------------------------------------------------

interface Feature {
    id: string;
    name: string;
    row: HTMLElement;
    toggle: HTMLInputElement;
    badge: HTMLElement | null;
    dependencies: string[];
    dependents: string[];
    wasEnabled: boolean;
    isLocked: boolean;
}

interface Change {
    enabled: boolean;
    // The feature whose switch was turned, the feature itself when it was turned.
    cause: string;
}

const features = new Map<string, Feature>();

// The row of the list holding an element: the rows are the elements the search filters.
function rowOf(element: Element | null | undefined) {
    return element?.closest<HTMLElement>("[data-filter-value]") ?? null;
}

document.querySelectorAll<HTMLInputElement>(".feature-switch").forEach((toggle) => {
    const id = toggle.dataset.featureId ?? "";
    const row = rowOf(toggle);

    if (!id || !row) {
        return;
    }

    features.set(id, {
        id,
        name: toggle.dataset.featureName ?? id,
        row,
        toggle,
        badge: row.querySelector<HTMLElement>(".feature-pending"),
        dependencies: (row.dataset.dependencies ?? "").split(" ").filter((dependency) => dependency !== ""),
        dependents: [],
        wasEnabled: toggle.defaultChecked,
        // A switch that can't be turned and stays on, unless the feature follows the features depending on it.
        isLocked: toggle.disabled && toggle.defaultChecked && row.dataset.isOnDemand !== "true",
    });
});

features.forEach((feature) => {
    feature.dependencies.forEach((dependency) => features.get(dependency)?.dependents.push(feature.id));
});

const groupSwitches = Array.from(document.querySelectorAll<HTMLInputElement>(".feature-group-switch"));

// The switches the user turned, by feature id.
const explicitChanges = new Map<string, boolean>();

function computeChanges() {
    const states = new Map<string, boolean>();
    const causes = new Map<string, string>();

    features.forEach((feature) => states.set(feature.id, feature.wasEnabled));

    // Disabled first, then enabled, as the server does.
    explicitChanges.forEach((enabled, id) => {
        if (enabled) {
            return;
        }

        states.set(id, false);
        causes.set(id, id);

        features.get(id)?.dependents.forEach((dependent) => {
            if (states.get(dependent)) {
                states.set(dependent, false);

                if (!causes.has(dependent)) {
                    causes.set(dependent, id);
                }
            }
        });
    });

    explicitChanges.forEach((enabled, id) => {
        if (!enabled) {
            return;
        }

        states.set(id, true);
        causes.set(id, id);

        features.get(id)?.dependencies.forEach((dependency) => {
            if (!states.get(dependency)) {
                states.set(dependency, true);
                causes.set(dependency, id);
            }
        });
    });

    const changes = new Map<string, Change>();

    states.forEach((enabled, id) => {
        if (enabled !== features.get(id)?.wasEnabled) {
            changes.set(id, { enabled, cause: causes.get(id) ?? id });
        }
    });

    return changes;
}

let currentChanges = new Map<string, Change>();

function format(template: string | undefined, values: Record<string, string>) {
    let result = template ?? "";

    Object.entries(values).forEach(([key, value]) => {
        result = result.replace(key, value);
    });

    return result;
}

function nameOf(id: string) {
    return features.get(id)?.name ?? id;
}

function pendingBadgeText(id: string, change: Change) {
    if (change.cause === id) {
        return change.enabled ? text.willEnable : text.willDisable;
    }

    return format(change.enabled ? text.enabledWith : text.disabledWith, { __NAME__: nameOf(change.cause) });
}

function pendingDetailsText(id: string, change: Change) {
    if (change.cause === id) {
        return change.enabled ? text.pendingEnable : text.pendingDisable;
    }

    return format(change.enabled ? text.pendingEnabledWith : text.pendingDisabledWith, { __NAME__: nameOf(change.cause) });
}

function render() {
    currentChanges = computeChanges();

    features.forEach((feature) => {
        const change = currentChanges.get(feature.id);
        feature.toggle.checked = change ? change.enabled : feature.wasEnabled;
        feature.row.classList.toggle("feature-row-pending", change !== undefined);

        if (feature.badge && !feature.badge.classList.contains("feature-pending-locked")) {
            feature.badge.textContent = change ? (pendingBadgeText(feature.id, change) ?? "") : "";
            feature.badge.classList.toggle("d-none", change === undefined);
        }
    });

    // The features the server is asked to change, their dependencies and dependents follow.
    if (changesContainer) {
        changesContainer.replaceChildren();

        explicitChanges.forEach((enabled, id) => {
            const input = document.createElement("input");
            input.type = "hidden";
            input.name = enabled ? "EnableIds" : "DisableIds";
            input.value = id;
            changesContainer.appendChild(input);
        });
    }

    const count = currentChanges.size;

    if (pendingSummary) {
        pendingSummary.textContent =
            count === 0 ? "" : count === 1 ? (text.oneChange ?? "") : format(text.manyChanges, { __COUNT__: count.toString() });
    }

    if (saveButton) {
        saveButton.disabled = count === 0;
    }

    if (discardButton) {
        discardButton.disabled = count === 0;
    }

    renderDetailsPending();
}

// The switches of a category that the switch of its header turns: the ones that can be turned, in the visible rows.
function groupFeatures(groupSwitch: HTMLInputElement) {
    const group = groupSwitch.closest(".feature-group");

    return Array.from(features.values()).filter(
        (feature) => !feature.toggle.disabled && isVisible(feature.row) && group?.contains(feature.row),
    );
}

// The switch of a category is an action: it only changes when it's turned, not with the switches of its features. It
// can't be turned while none of its features can be.
function renderGroupSwitches() {
    groupSwitches.forEach((groupSwitch) => {
        groupSwitch.disabled = groupFeatures(groupSwitch).length === 0;
    });
}

function showLockedMessage(feature: Feature, lockedBy: Feature) {
    const badge = feature.badge;

    if (!badge) {
        return;
    }

    badge.textContent = format(text.locked, { __NAME__: lockedBy.name });
    badge.classList.remove("d-none", "text-bg-warning");
    badge.classList.add("text-bg-danger", "feature-pending-locked");

    window.setTimeout(() => {
        badge.classList.remove("text-bg-danger", "feature-pending-locked");
        badge.classList.add("text-bg-warning");
        render();
    }, 4000);
}

function setFeatureState(feature: Feature, enabled: boolean) {
    if (!enabled) {
        // A feature can't be disabled while a feature that can't be disabled depends on it.
        const lockedBy = feature.dependents
            .map((dependent) => features.get(dependent))
            .find((dependent) => dependent?.isLocked);

        if (lockedBy) {
            showLockedMessage(feature, lockedBy);
            render();

            return;
        }
    }

    if (enabled === feature.wasEnabled) {
        explicitChanges.delete(feature.id);
    } else {
        explicitChanges.set(feature.id, enabled);
    }

    // A change undoes the changes it contradicts: disabling a feature undoes enabling the features depending on it,
    // and enabling a feature undoes disabling the features it depends on.
    explicitChanges.forEach((otherEnabled, otherId) => {
        if (otherId === feature.id || otherEnabled === enabled) {
            return;
        }

        const other = features.get(otherId);

        if (!enabled && other?.dependencies.includes(feature.id)) {
            explicitChanges.delete(otherId);
        }

        if (enabled && feature.dependencies.includes(otherId)) {
            explicitChanges.delete(otherId);
        }
    });

    render();
}

features.forEach((feature) => {
    feature.toggle.addEventListener("change", () => setFeatureState(feature, feature.toggle.checked));
});

// Turning on the switch of a category turns on all its switches, turning it off turns them all off. It starts on when
// all the features of the category that can be turned are enabled.
groupSwitches.forEach((groupSwitch) => {
    const group = groupSwitch.closest(".feature-group");
    const groupItems = Array.from(features.values()).filter((feature) => !feature.toggle.disabled && group?.contains(feature.row));

    groupSwitch.checked = groupSwitch.defaultChecked = groupItems.length > 0 && groupItems.every((feature) => feature.wasEnabled);

    groupSwitch.addEventListener("change", () => {
        const enabled = groupSwitch.checked;

        groupFeatures(groupSwitch).forEach((feature) => {
            if (feature.toggle.checked !== enabled) {
                setFeatureState(feature, enabled);
            }
        });

        render();
    });
});

discardButton?.addEventListener("click", () => {
    explicitChanges.clear();
    groupSwitches.forEach((groupSwitch) => {
        groupSwitch.checked = groupSwitch.defaultChecked;
    });
    render();
});

function escapeHtml(value: string) {
    const element = document.createElement("span");
    element.textContent = value;

    return element.innerHTML;
}

function listHtml(title: string | undefined, ids: string[]) {
    if (ids.length === 0) {
        return "";
    }

    const items = ids
        .map((id) => nameOf(id))
        .sort((a, b) => a.localeCompare(b))
        .map((name) => `<li>${escapeHtml(name)}</li>`)
        .join("");

    return `<span class="d-block fw-semibold">${escapeHtml(title ?? "")}</span><ul class="mb-3">${items}</ul>`;
}

let confirmed = false;

form?.addEventListener("submit", (e) => {
    if (confirmed) {
        return;
    }

    e.preventDefault();

    if (currentChanges.size === 0) {
        return;
    }

    const enabledIds = Array.from(currentChanges).filter(([, change]) => change.enabled).map(([id]) => id);
    const disabledIds = Array.from(currentChanges).filter(([, change]) => !change.enabled).map(([id]) => id);

    confirmDialog({
        title: escapeHtml(text.confirmTitle ?? ""),
        message:
            listHtml(text.confirmEnable, enabledIds) +
            listHtml(text.confirmDisable, disabledIds) +
            `<span class="d-block text-body-secondary">${escapeHtml(text.confirmRestart ?? "")}</span>`,
        okText: escapeHtml(text.confirmOk ?? ""),
        cancelText: escapeHtml(text.confirmCancel ?? ""),
        okClass: "btn-primary",
        cancelClass: "btn-secondary",
        callback: (response: boolean) => {
            if (!response) {
                return;
            }

            confirmed = true;

            // The name of the submit button selects the action on the server.
            const input = document.createElement("input");
            input.type = "hidden";
            input.name = saveButton?.name ?? "submit.Save";
            input.value = saveButton?.value ?? "submit.Save";
            form.appendChild(input);
            form.submit();
        },
    });
});

// Leaving the page would lose the changes that are not saved.
window.addEventListener("beforeunload", (e) => {
    if (!confirmed && currentChanges.size > 0) {
        e.preventDefault();
    }
});

// ---------------------------------------------------------------------------------------------------------------
// Details
// ---------------------------------------------------------------------------------------------------------------

const detailsCache = new Map<string, string>();
let selectedFeatureId: string | null = null;
let detailsRequest = 0;

function detailsButtonOf(id: string) {
    return document.querySelector<HTMLButtonElement>(`.feature-details-button[data-feature-id="${CSS.escape(id)}"]`);
}

function renderDetailsPending() {
    const pending = detailsBody?.querySelector<HTMLElement>(".feature-details-pending");

    if (!pending || !selectedFeatureId) {
        return;
    }

    const change = currentChanges.get(selectedFeatureId);
    pending.textContent = change ? (pendingDetailsText(selectedFeatureId, change) ?? "") : "";
    pending.classList.toggle("d-none", change === undefined);
}

function updateStickyOffset() {
    // The card stays under the filter bar, which sticks under the top bar.
    layout?.style.setProperty("--features-sticky-offset", `${filterForm?.offsetHeight ?? 0}px`);
}

function offcanvas() {
    return detailsPanel ? bootstrap.Offcanvas.getOrCreateInstance(detailsPanel) : null;
}

async function openDetails(id: string) {
    const button = detailsButtonOf(id);

    if (!button || !detailsBody || !detailsTitle) {
        return;
    }

    if (selectedFeatureId) {
        const previous = detailsButtonOf(selectedFeatureId);
        previous?.setAttribute("aria-expanded", "false");
        rowOf(previous)?.classList.remove("feature-row-selected");
    }

    selectedFeatureId = id;
    button.setAttribute("aria-expanded", "true");
    rowOf(button)?.classList.add("feature-row-selected");

    detailsTitle.textContent = nameOf(id) || (button.textContent ?? "");
    detailsColumn?.classList.remove("d-lg-none");

    if (!LargeScreenQuery.matches) {
        offcanvas()?.show();
    }

    const request = ++detailsRequest;
    let html = detailsCache.get(id);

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
            detailsCache.set(id, html);
        } catch {
            if (request === detailsRequest) {
                detailsBody.innerHTML = `<div class="alert alert-danger mb-0" role="alert">${escapeHtml(text.loadError ?? "")}</div>`;
            }

            return;
        }
    }

    // A slower answer for a feature that is no longer selected is ignored.
    if (request !== detailsRequest) {
        return;
    }

    detailsBody.innerHTML = html;
    detailsBody.scrollTop = 0;
    renderDetailsPending();
}

function closeDetails() {
    if (!selectedFeatureId) {
        return;
    }

    const button = detailsButtonOf(selectedFeatureId);
    button?.setAttribute("aria-expanded", "false");
    rowOf(button)?.classList.remove("feature-row-selected");

    selectedFeatureId = null;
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

    const detailsButton = target.closest<HTMLElement>(".feature-details-button");

    if (detailsButton) {
        const id = detailsButton.dataset.featureId ?? "";

        if (id === selectedFeatureId && LargeScreenQuery.matches) {
            closeDetails();
        } else {
            openDetails(id);
        }

        return;
    }

    const videoButton = target.closest<HTMLElement>(".feature-video-play");

    if (videoButton) {
        playVideo(videoButton.dataset.player ?? "", videoButton.dataset.playerUrl ?? "", videoButton.dataset.videoTitle ?? "");

        return;
    }

    // A feature named in the details opens in their place.
    const detailsLink = target.closest<HTMLElement>(".feature-details-link");

    if (detailsLink) {
        const id = detailsLink.dataset.featureId ?? "";
        openDetails(id);

        const row = features.get(id)?.row ?? rowOf(detailsButtonOf(id));

        if (row && isVisible(row)) {
            row.scrollIntoView({ block: "nearest", behavior: "smooth" });
        }

        return;
    }

    if (target.closest(".feature-details-close")) {
        closeDetails();

        return;
    }

    const copyButton = target.closest<HTMLButtonElement>(".feature-details-copy");

    if (copyButton) {
        navigator.clipboard?.writeText(copyButton.dataset.copyText ?? "").then(() => {
            const icon = copyButton.querySelector("i");
            icon?.classList.replace("fa-copy", "fa-check");
            copyButton.title = copyButton.dataset.copiedText ?? "";

            window.setTimeout(() => icon?.classList.replace("fa-check", "fa-copy"), 1500);
        });

        return;
    }

    // A click anywhere else on a row, but on its switch, its links or its buttons, opens its details too.
    const row = target.closest<HTMLElement>(".feature-group [data-filter-value]");

    if (row && !target.closest("a, button, input, label, .form-check, .dropdown-menu")) {
        const id = row.dataset.featureId ?? "";

        if (id !== selectedFeatureId) {
            openDetails(id);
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
    if (!LargeScreenQuery.matches && selectedFeatureId) {
        closeDetails();
    }
});

// ---------------------------------------------------------------------------------------------------------------
// Videos
// ---------------------------------------------------------------------------------------------------------------

const videoModal = document.getElementById("feature-video-modal");
const videoPlayer = document.getElementById("feature-video-player");
const videoTitle = document.getElementById("feature-video-title");

// The players the admin embeds: the ones the server picks for a video, never another address.
const embeddedPlayers = ["https://www.youtube-nocookie.com/embed/", "https://player.vimeo.com/video/"];

function playVideo(player: string, url: string, title: string) {
    if (!videoModal || !videoPlayer) {
        return;
    }

    let element: HTMLElement;

    if (player === "embed" && embeddedPlayers.some((prefix) => url.startsWith(prefix))) {
        // The player is only added now, so the video's service isn't contacted before a video is played.
        const iframe = document.createElement("iframe");
        iframe.src = `${url}${url.includes("?") ? "&" : "?"}autoplay=1&rel=0`;
        iframe.title = title;
        iframe.allow = "accelerometer; autoplay; clipboard-write; encrypted-media; fullscreen; gyroscope; picture-in-picture; web-share";
        iframe.referrerPolicy = "strict-origin-when-cross-origin";
        iframe.allowFullscreen = true;
        element = iframe;
    } else if (player === "file" && /^https?:\/\//i.test(url)) {
        const video = document.createElement("video");
        video.src = url;
        video.title = title;
        video.controls = true;
        video.autoplay = true;
        video.preload = "metadata";
        element = video;
    } else {
        return;
    }

    videoPlayer.replaceChildren(element);

    if (videoTitle) {
        videoTitle.textContent = title;
    }

    bootstrap.Modal.getOrCreateInstance(videoModal).show();
}

// Closing the dialog removes the player, which stops the video.
videoModal?.addEventListener("hidden.bs.modal", () => videoPlayer?.replaceChildren());

window.addEventListener("resize", updateStickyOffset);

updateStickyOffset();
applyFilters();
render();
