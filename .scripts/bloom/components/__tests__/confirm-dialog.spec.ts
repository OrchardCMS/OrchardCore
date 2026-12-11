import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { confirmDialog, toButtonClasses } from "../confirm-dialog";

// A stand-in for Bootstrap's Modal: records show/hide and fires hidden.bs.modal on hide, as Bootstrap does.
class FakeModal {
    static instances: FakeModal[] = [];
    shown = false;
    disposed = false;

    constructor(public element: HTMLElement) {
        FakeModal.instances.push(this);
    }

    show() {
        this.shown = true;
    }

    hide() {
        this.shown = false;
        this.element.dispatchEvent(new Event("hidden.bs.modal"));
    }

    dispose() {
        this.disposed = true;
    }
}

const payload = "<img src=x onerror=\"window.__r1 = true\">";

const modal = () => document.getElementById("confirmRemoveModal") as HTMLElement;

describe("confirmDialog", () => {
    beforeEach(() => {
        FakeModal.instances = [];
        (globalThis as unknown as { bootstrap: unknown }).bootstrap = { Modal: FakeModal };
        document.body.innerHTML =
            '<div id="confirmRemoveModalMetadata" data-title="Delete" data-message="Are you sure?" data-ok-text="Ok" ' +
            'data-cancel-text="Cancel" data-ok-class="btn-danger" data-cancel-class="btn-secondary"></div>';
    });

    afterEach(() => {
        document.body.innerHTML = "";
        delete (window as unknown as { __r1?: boolean }).__r1;
    });

    it("Show_MessageWithMarkup_RendersItAsText", () => {
        confirmDialog({ message: payload, callback: () => {} });

        const body = modal().querySelector(".modal-body p") as HTMLElement;
        expect(body.textContent).toBe(payload);
        expect(modal().querySelector("img")).toBeNull();
    });

    it("Show_MessageWithLineBreaks_KeepsThemAsText", () => {
        const message = "Enable:\n• Media\n• Search\n\nThe site restarts.";
        confirmDialog({ message, callback: () => {} });

        const body = modal().querySelector(".modal-body p") as HTMLElement;
        expect(body.textContent).toBe(message);
        expect(body.style.whiteSpace).toBe("pre-line");
        expect(body.children.length).toBe(0);
    });

    it("Show_TitleAndButtonTextsWithMarkup_RenderThemAsText", () => {
        confirmDialog({ title: payload, okText: payload, cancelText: "<b>No</b>", callback: () => {} });

        expect(modal().querySelector(".modal-title")!.textContent).toBe(payload);
        expect(document.getElementById("modalOkButton")!.textContent).toBe(payload);
        expect(document.getElementById("modalCancelButton")!.textContent).toBe("<b>No</b>");
        expect(modal().querySelector("img, b")).toBeNull();
    });

    it("Show_DataAttributeDecodedByTheBrowser_StaysText", () => {
        // Razor encodes the attribute; the page's parser decodes it and dataset hands the script the markup, as in the
        // Recycle Bin's «Permanently delete» message.
        document.body.insertAdjacentHTML(
            "beforeend",
            '<a id="purge" data-message="Permanently delete &quot;&lt;img src=x onerror=alert(1)&gt;&quot;?"></a>',
        );
        const button = document.getElementById("purge") as HTMLElement;
        expect(button.dataset.message).toBe('Permanently delete "<img src=x onerror=alert(1)>"?');

        confirmDialog({ ...button.dataset, callback: () => {} });

        expect(modal().querySelector(".modal-body p")!.textContent).toBe('Permanently delete "<img src=x onerror=alert(1)>"?');
        expect(modal().querySelector("img")).toBeNull();
    });

    it("Show_NoOverrides_UsesTheLayoutsDefaults", () => {
        confirmDialog({ callback: () => {} });

        expect(modal().querySelector(".modal-title")!.textContent).toBe("Delete");
        expect(modal().querySelector(".modal-body p")!.textContent).toBe("Are you sure?");
        expect(document.getElementById("modalOkButton")!.className).toBe("btn btn-danger");
        expect(document.getElementById("modalCancelButton")!.className).toBe("btn btn-secondary");
        expect(FakeModal.instances[0].shown).toBe(true);
    });

    it("Show_ClassTokens_KeepsThem", () => {
        confirmDialog({ okClass: "btn-primary text-white", cancelClass: "btn-outline-secondary", callback: () => {} });

        expect(document.getElementById("modalOkButton")!.className).toBe("btn btn-primary text-white");
        expect(document.getElementById("modalCancelButton")!.className).toBe("btn btn-outline-secondary");
    });

    it("Show_ClassWithAttributeInjection_FallsBackToTheDefault", () => {
        confirmDialog({ okClass: 'btn-danger" onclick="window.__r1 = true', callback: () => {} });

        const ok = document.getElementById("modalOkButton")!;
        expect(ok.className).toBe("btn btn-danger");
        expect(ok.hasAttribute("onclick")).toBe(false);
    });

    it("Ok_CallsBackTrueAndRemovesTheModal", () => {
        const callback = vi.fn();
        confirmDialog({ callback });

        document.getElementById("modalOkButton")!.click();

        expect(callback).toHaveBeenCalledWith(true);
        expect(modal()).toBeNull();
        expect(FakeModal.instances[0].disposed).toBe(true);
    });

    it("Cancel_CallsBackFalse", () => {
        const callback = vi.fn();
        confirmDialog({ callback });

        document.getElementById("modalCancelButton")!.click();

        expect(callback).toHaveBeenCalledWith(false);
        expect(modal()).toBeNull();
    });
});

describe("toButtonClasses", () => {
    it.each([
        ["btn-danger", "btn-danger"],
        [" btn-primary  btn-sm ", "btn-primary  btn-sm"],
        ['btn" onclick="x', "fallback"],
        ["btn<script>", "fallback"],
        ["", "fallback"],
        [undefined, "fallback"],
    ])("ToButtonClasses_%s_Returns_%s", (value, expected) => {
        expect(toButtonClasses(value, "fallback")).toBe(expected);
    });
});
