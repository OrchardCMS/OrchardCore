import { getDatasetJson } from "@orchardcore/bloom/helpers/dataset";

declare const Vue: {
    createApp(options: Record<string, unknown>): { mount(selector: string): void };
};

interface TranslationString {
    context: string;
    key: string;
    value: string;
    plural?: string | null;
    values?: string[];
    fallback?: string[] | null;
    metadata?: string[];
    formatArguments?: string[];
    changed?: boolean;
}

interface TranslationSubGroup {
    name: string;
    strings: TranslationString[];
}

interface TranslationProvider {
    name: string;
    strings: TranslationString[];
    subGroups?: TranslationSubGroup[];
}

interface Culture {
    name: string;
    displayName: string;
    canEdit: boolean;
}

interface TranslationMessages {
    saved: string;
    failedDefault: string;
    savingError: string;
    discardConfirm: string;
    loadError: string;
    incompletePlural: string;
    importError: string;
    imported: string;
    importFileRequired: string;
    summary: string;
    oneChange: string;
    manyChanges: string;
    translation: string;
    pluralForm: string;
}

interface PluralForm {
    description: string;
    examples: number[];
}

interface EditorInstance {
    cultures: Culture[];
    currentCulture: string;
    loadedCulture: string;
    providers: TranslationProvider[];
    pluralForms: PluralForm[];
    isReadOnly: boolean;
    saveUrl?: string;
    getStringsUrl?: string;
    importUrl?: string;
    exportUrl?: string;
    isUiLocalization: boolean;
    isImporting: boolean;
    importFile: File | null;
    editRevision: number;
    searchQuery: string;
    categoryFilter: string;
    showMissingOnly: boolean;
    missingEntries: Set<TranslationString>;
    autoSave: boolean;
    isDirty: boolean;
    isLoading: boolean;
    isSaving: boolean;
    autoSaveTimeout: ReturnType<typeof setTimeout> | null;
    collapsed: Record<string, boolean>;
    canEditCurrentCulture: boolean;
    filteredProviders: TranslationProvider[];
    $refs: { importModal?: HTMLElement; importFileInput?: HTMLInputElement };
    getTotalStringsCount(provider: TranslationProvider): number;
    getTotalTranslatedCount(provider: TranslationProvider): number;
    getFilteredGroups(provider: TranslationProvider): TranslationSubGroup[];
    resetImport(): void;
    scheduleAutoSave(): void;
    getFilteredStrings(strings: TranslationString[]): TranslationString[];
    getFilteredSubGroups(provider: TranslationProvider): TranslationSubGroup[];
    getAllStrings(): TranslationString[];
    getEntries(): TranslationString[];
    hasTranslation(str: TranslationString): boolean;
    hasOverride(str: TranslationString): boolean;
    hasInvalidChanges(): boolean;
    snapshotMissing(): void;
    onTranslationChange(str: TranslationString): void;
    cancelAutoSave(): void;
    loadCulture(culture: string): Promise<boolean>;
    saveTranslations(): Promise<void>;
    showNotification(message: string, type: string): void;
    createToastContainer(): HTMLElement;
}

const editorEl = document.getElementById("translation-editor");

const readResponse = async (response: Response, fallbackMessage: string) => {
    if (!response.ok || response.redirected) {
        const body = response.headers.get("Content-Type")?.includes("application/json") ? await response.json() : null;
        throw new Error(body?.message || fallbackMessage);
    }
    return response.json();
};

if (editorEl) {
    const cultures = getDatasetJson<Culture[]>(editorEl, "cultures") ?? [];
    const providers = getDatasetJson<TranslationProvider[]>(editorEl, "providers") ?? [];
    const pluralForms = getDatasetJson<PluralForm[]>(editorEl, "pluralForms") ?? [];
    const messages = getDatasetJson<TranslationMessages>(editorEl, "messages") ?? ({} as TranslationMessages);

    const numberFormat = new Intl.NumberFormat(document.documentElement.lang || undefined);
    const compactNumberFormat = new Intl.NumberFormat(document.documentElement.lang || undefined, { notation: "compact" });

    const getAntiForgeryToken = () => {
        const input = editorEl.querySelector<HTMLInputElement>('input[name="__RequestVerificationToken"]');
        return input ? input.value : "";
    };

    // Large catalogs start with only the first section expanded, collapsed sections aren't rendered.
    const totalStrings = providers.reduce(
        (sum, p) => sum + (p.strings || []).length + (p.subGroups || []).reduce((count, g) => count + g.strings.length, 0),
        0,
    );
    const initialCollapsed: Record<string, boolean> =
        totalStrings > 500 ? Object.fromEntries(providers.slice(1).map(p => [p.name, true])) : {};

    const { createApp } = Vue;

    const app = createApp({
        data() {
            return {
                cultures,
                currentCulture: editorEl.dataset.currentCulture || "",
                loadedCulture: editorEl.dataset.currentCulture || "",
                providers,
                pluralForms,
                isReadOnly: editorEl.dataset.isReadOnly === "true",
                saveUrl: editorEl.dataset.saveUrl,
                getStringsUrl: editorEl.dataset.getStringsUrl,
                importUrl: editorEl.dataset.importUrl,
                exportUrl: editorEl.dataset.exportUrl,
                isUiLocalization: editorEl.dataset.uiLocalization === "true",
                isImporting: false,
                importFile: null as File | null,
                editRevision: 0,
                searchQuery: editorEl.dataset.search || "",
                categoryFilter: "",
                showMissingOnly: false,
                missingEntries: new Set<TranslationString>(),
                autoSave: true,
                isDirty: false,
                isLoading: false,
                isSaving: false,
                autoSaveTimeout: null as ReturnType<typeof setTimeout> | null,
                collapsed: initialCollapsed,
                messages,
            };
        },
        mounted(this: EditorInstance) {
            window.addEventListener("beforeunload", event => {
                if (this.isDirty) {
                    event.preventDefault();
                    event.returnValue = "";
                }
            });
            document.addEventListener("keydown", event => {
                if ((event.ctrlKey || event.metaKey) && !event.altKey && event.key.toLowerCase() === "s" && !this.isReadOnly) {
                    event.preventDefault();
                    this.saveTranslations();
                }
            });
            this.$refs.importModal?.addEventListener("hidden.bs.modal", () => this.resetImport());
        },
        watch: {
            // The missing entries are captured when the filter is applied, so entries being translated stay visible.
            showMissingOnly(this: EditorInstance, value: boolean) {
                if (value) this.snapshotMissing();
            },
            providers(this: EditorInstance) {
                this.snapshotMissing();
            },
        },
        computed: {
            filteredProviders(this: EditorInstance) {
                let result = this.providers;

                if (this.categoryFilter) {
                    result = result.filter((p: TranslationProvider) => p.name === this.categoryFilter);
                }

                return result.filter(
                    (p: TranslationProvider) =>
                        this.getFilteredStrings(p.strings).length > 0 || this.getFilteredSubGroups(p).length > 0,
                );
            },
            canEditCurrentCulture(this: EditorInstance) {
                const culture = this.cultures.find((c: Culture) => c.name === this.currentCulture);
                return culture && culture.canEdit;
            },
            totalCount(this: EditorInstance) {
                return this.providers.reduce((sum, p) => sum + this.getTotalStringsCount(p), 0);
            },
            translatedCount(this: EditorInstance) {
                return this.providers.reduce((sum, p) => sum + this.getTotalTranslatedCount(p), 0);
            },
            shownCount(this: EditorInstance) {
                return this.filteredProviders.reduce(
                    (sum, p) => sum + this.getFilteredGroups(p).reduce((count, g) => count + g.strings.length, 0),
                    0,
                );
            },
            pendingSummary(this: EditorInstance) {
                if (!this.isDirty) return "";
                const count = this.getEntries().filter(str => str.changed).length;
                return count === 1 ? messages.oneChange : (messages.manyChanges ?? "").replace("{0}", String(count));
            },
            summary(this: EditorInstance & { shownCount: number; totalCount: number; translatedCount: number }) {
                return (messages.summary ?? "")
                    .replace("{0}", String(this.shownCount))
                    .replace("{1}", String(this.totalCount))
                    .replace("{2}", String(this.translatedCount));
            },
        },
        methods: {
            getFilteredStrings(this: EditorInstance, strings: TranslationString[]) {
                if (!strings) return [];
                let result = strings;

                if (this.showMissingOnly) {
                    result = result.filter((s: TranslationString) => this.missingEntries.has(s));
                }

                if (this.searchQuery) {
                    const query = this.searchQuery.toLowerCase();
                    result = result.filter(
                        (s: TranslationString) =>
                            s.key.toLowerCase().includes(query) || (s.value && s.value.toLowerCase().includes(query)) ||
                            s.fallback?.some(value => value?.toLowerCase().includes(query)) ||
                            (this.isUiLocalization && (
                                s.context.toLowerCase().includes(query) || s.plural?.toLowerCase().includes(query) ||
                                s.values?.some(value => value?.toLowerCase().includes(query)) ||
                                s.metadata?.some(value => value.toLowerCase().includes(query))
                            )),
                    );
                }

                return result;
            },
            getFilteredSubGroups(this: EditorInstance, provider: TranslationProvider) {
                if (!provider.subGroups) return [];

                return provider.subGroups.filter((sg) => this.getFilteredStrings(sg.strings).length > 0);
            },
            getFilteredGroups(this: EditorInstance, provider: TranslationProvider) {
                const groups: TranslationSubGroup[] = [];
                const strings = this.getFilteredStrings(provider.strings);
                if (strings.length > 0) {
                    groups.push({ name: "", strings });
                }
                for (const group of provider.subGroups || []) {
                    const filtered = this.getFilteredStrings(group.strings);
                    if (filtered.length > 0) {
                        groups.push({ name: group.name, strings: filtered });
                    }
                }
                return groups;
            },
            isExpanded(this: EditorInstance, provider: TranslationProvider) {
                // Filtering shows every match, so collapsed sections don't hide search results.
                return Boolean(this.searchQuery || this.showMissingOnly || this.categoryFilter) || !this.collapsed[provider.name];
            },
            toggleExpanded(this: EditorInstance & { isExpanded(p: TranslationProvider): boolean }, provider: TranslationProvider) {
                this.collapsed = { ...this.collapsed, [provider.name]: this.isExpanded(provider) };
            },
            setAllExpanded(this: EditorInstance, expanded: boolean) {
                this.collapsed = expanded ? {} : Object.fromEntries(this.providers.map(p => [p.name, true]));
            },
            getProgress(this: EditorInstance, provider: TranslationProvider) {
                const total = this.getTotalStringsCount(provider);
                return total === 0 ? 0 : Math.round((this.getTotalTranslatedCount(provider) * 100) / total);
            },
            getTotalStringsCount(provider: TranslationProvider) {
                let count = (provider.strings || []).length;
                if (provider.subGroups) {
                    count += provider.subGroups.reduce((sum, sg) => sum + (sg.strings || []).length, 0);
                }
                return count;
            },
            getTotalTranslatedCount(this: EditorInstance, provider: TranslationProvider) {
                let count = (provider.strings || []).filter((s) => this.hasTranslation(s)).length;
                if (provider.subGroups) {
                    count += provider.subGroups.reduce(
                        (sum, sg) => sum + (sg.strings || []).filter((s) => this.hasTranslation(s)).length,
                        0,
                    );
                }
                return count;
            },
            hasTranslation(this: EditorInstance, str: TranslationString) {
                // Entries without an override use the translation of the localization files, or of a parent culture.
                return this.hasOverride(str) || Boolean(str.fallback?.some(value => value?.length > 0));
            },
            snapshotMissing(this: EditorInstance) {
                this.missingEntries = new Set(this.getEntries().filter(str => !this.hasTranslation(str)));
            },
            hasOverride(this: EditorInstance, str: TranslationString) {
                return str.values ? str.values.every(value => value?.length > 0) : Boolean(str.value?.trim());
            },
            getPlaceholder(this: EditorInstance, str: TranslationString, form: number) {
                return str.fallback?.[form] || (form === 0 ? str.key : str.plural) || "";
            },
            getPluralFormLabel(this: EditorInstance, form: number) {
                const example = this.pluralForms[form]?.examples[0];
                return example === undefined ? String(form) : compactNumberFormat.format(example);
            },
            getPluralFormTitle(this: EditorInstance, form: number) {
                const pluralForm = this.pluralForms[form];
                if (!pluralForm?.examples.length) {
                    return pluralForm?.description ?? "";
                }

                const examples = pluralForm.examples.map(example => numberFormat.format(example)).join(", ");
                return messages.pluralForm.replace("{0}", pluralForm.description).replace("{1}", examples);
            },
            hasInvalidChanges(this: EditorInstance) {
                return this.isUiLocalization && this.getEntries().some(str =>
                    str.changed && str.values?.some(value => value?.length > 0) && !this.hasOverride(str));
            },
            onTranslationChange(this: EditorInstance, str: TranslationString) {
                str.changed = true;
                this.editRevision++;
                this.isDirty = true;

                if (this.autoSave && !this.isReadOnly && this.canEditCurrentCulture) {
                    this.scheduleAutoSave();
                }
            },
            scheduleAutoSave(this: EditorInstance) {
                this.cancelAutoSave();

                this.autoSaveTimeout = setTimeout(() => {
                    if (this.autoSave && !this.hasInvalidChanges()) {
                        this.saveTranslations();
                    }
                }, 2000);
            },
            cancelAutoSave(this: EditorInstance) {
                if (this.autoSaveTimeout) {
                    clearTimeout(this.autoSaveTimeout);
                    this.autoSaveTimeout = null;
                }
            },
            restoreFallback(this: EditorInstance, str: TranslationString) {
                if (this.isReadOnly || !str.values) return;
                str.values = str.values.map(() => "");
                this.onTranslationChange(str);
            },
            getEntries(this: EditorInstance) {
                return this.providers.flatMap(provider => [
                    ...provider.strings,
                    ...(provider.subGroups || []).flatMap(group => group.strings),
                ]);
            },
            getAllStrings(this: EditorInstance) {
                return this.getEntries().filter(str => !this.isUiLocalization || str.changed).map(str =>
                    this.isUiLocalization
                        ? { context: str.context, key: str.key, plural: str.plural, value: "",
                            values: str.values?.every(value => !value) ? [] : [...(str.values || [])] }
                        : { context: str.context, key: str.key, value: str.value || "" });
            },
            async saveTranslations(this: EditorInstance) {
                if (this.isReadOnly || !this.canEditCurrentCulture || this.isSaving || this.isLoading || !this.isDirty) {
                    return;
                }
                this.cancelAutoSave();
                if (this.hasInvalidChanges()) {
                    this.showNotification(messages.incompletePlural, "danger");
                    return;
                }

                this.isSaving = true;
                const revision = this.editRevision;
                const changes = this.getEntries().filter(str => str.changed).map(str => ({
                    str, snapshot: JSON.stringify(str.values ?? str.value),
                }));

                try {
                    const translations = this.getAllStrings();

                    const response = await fetch(this.saveUrl ?? "", {
                        method: "POST",
                        headers: {
                            "Content-Type": "application/json",
                            RequestVerificationToken: getAntiForgeryToken(),
                        },
                        body: JSON.stringify({ culture: this.currentCulture, translations }),
                    });

                    await readResponse(response, messages.failedDefault);
                    for (const { str, snapshot } of changes) {
                        if (snapshot === JSON.stringify(str.values ?? str.value)) {
                            str.changed = false;
                        }
                    }
                    this.isDirty = this.editRevision !== revision;
                    this.showNotification(messages.saved, "success");
                } catch (error) {
                    console.error("Save error:", error);
                    this.showNotification(error instanceof Error ? error.message : messages.savingError, "danger");
                } finally {
                    this.isSaving = false;
                    if (this.editRevision !== revision && this.autoSave) this.scheduleAutoSave();
                }
            },
            async onCultureChange(this: EditorInstance, event: Event) {
                const select = event.target as HTMLSelectElement;
                const culture = select.value;
                // Reset the native selection too: a cancelled v-model update can leave Vue's previous value unchanged.
                this.currentCulture = this.loadedCulture;
                select.value = this.loadedCulture;
                if (this.isSaving || this.isLoading || (this.isDirty && !confirm(messages.discardConfirm))) {
                    return;
                }
                this.cancelAutoSave();
                await this.loadCulture(culture);
            },
            async loadCulture(this: EditorInstance, culture: string) {
                this.cancelAutoSave();

                this.isLoading = true;

                try {
                    const response = await fetch(
                        `${this.getStringsUrl}?translationCulture=${encodeURIComponent(culture)}`,
                    );
                    const data = await readResponse(response, messages.loadError);
                    this.providers = data.providers;
                    this.pluralForms = data.pluralForms ?? [];
                    this.loadedCulture = this.currentCulture = data.culture;
                    this.isDirty = false;
                    this.editRevision = 0;

                    const selected = this.cultures.find((c: Culture) => c.name === this.loadedCulture);
                    this.isReadOnly = !selected || !selected.canEdit;
                    return true;
                } catch (error) {
                    console.error("Load error:", error);
                    this.currentCulture = this.loadedCulture;
                    this.showNotification(error instanceof Error ? error.message : messages.loadError, "danger");
                    return false;
                } finally {
                    this.isLoading = false;
                }
            },
            resetImport(this: EditorInstance) {
                this.importFile = null;
                if (this.$refs.importFileInput) {
                    this.$refs.importFileInput.value = "";
                }
            },
            onImportFileChange(this: EditorInstance, event: Event) {
                this.importFile = (event.target as HTMLInputElement).files?.[0] ?? null;
            },
            async importTranslations(this: EditorInstance) {
                if (this.isReadOnly || !this.canEditCurrentCulture || this.isSaving || this.isLoading) return;
                if (!this.importFile || this.importFile.size === 0 || this.importFile.size > 2 * 1024 * 1024) {
                    this.showNotification(messages.importFileRequired, "danger");
                    return;
                }
                if (this.isDirty && !confirm(messages.discardConfirm)) return;
                this.cancelAutoSave();
                this.isSaving = true;
                this.isImporting = true;
                const form = new FormData();
                form.append("translationCulture", this.loadedCulture);
                form.append("file", this.importFile);
                form.append("__RequestVerificationToken", getAntiForgeryToken());
                try {
                    const response = await fetch(this.importUrl ?? "", { method: "POST", body: form });
                    await readResponse(response, messages.importError);
                    if (this.$refs.importModal) {
                        bootstrap.Modal.getOrCreateInstance(this.$refs.importModal).hide();
                    }
                    this.resetImport();
                    this.showNotification(messages.imported, "success");
                    this.isDirty = false;
                    if (!await this.loadCulture(this.loadedCulture)) {
                        this.isReadOnly = true;
                    }
                } catch (error) {
                    console.error("Import error:", error);
                    this.showNotification(error instanceof Error ? error.message : messages.importError, "danger");
                } finally {
                    this.isSaving = false;
                    this.isImporting = false;
                }
            },
            showNotification(this: EditorInstance, message: string, type: string) {
                const toastContainer =
                    document.querySelector<HTMLElement>(".toast-container") || this.createToastContainer();
                const toastId = "toast-" + Date.now();

                const toastHtml = `
                    <div id="${toastId}" class="toast align-items-center text-white bg-${type} border-0" role="alert" aria-live="assertive" aria-atomic="true">
                        <div class="d-flex">
                            <div class="toast-body"></div>
                            <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Close"></button>
                        </div>
                    </div>
                `;

                toastContainer.insertAdjacentHTML("beforeend", toastHtml);
                const toastEl = document.getElementById(toastId);
                if (!toastEl) return;
                const body = toastEl.querySelector<HTMLElement>(".toast-body");
                if (body) body.textContent = message;
                const toast = new bootstrap.Toast(toastEl, { delay: 3000 });
                toast.show();

                toastEl.addEventListener("hidden.bs.toast", () => toastEl.remove());
            },
            createToastContainer() {
                const container = document.createElement("div");
                container.className = "toast-container position-fixed top-0 end-0 p-3";
                container.style.zIndex = "1100";
                document.body.appendChild(container);
                return container;
            },
        },
    });

    app.mount("#translation-editor");
}
