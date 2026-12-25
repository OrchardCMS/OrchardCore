// Shows the tab of the first invalid field of a submitted form. The browser can't focus a field of a hidden tab: it
// would block the submit without displaying the message of the field.

declare const bootstrap: typeof import("bootstrap");

// The event is raised on each invalid field before the browser focuses the first one. It doesn't bubble, so it is captured.
document.addEventListener(
    "invalid",
    (event) => {
        const field = event.target as HTMLInputElement;

        // A fieldset is invalid too when one of its fields is.
        if (field.form?.querySelector(":invalid:not(fieldset)") !== field) {
            return;
        }

        // Tabs can be nested.
        for (let pane = field.closest(".tab-pane"); pane; pane = pane.parentElement!.closest(".tab-pane")) {
            const tab = document.querySelector(`[data-bs-toggle="tab"][href="#${pane.id}"]`);

            if (tab) {
                bootstrap.Tab.getOrCreateInstance(tab).show();
            }
        }
    },
    true,
);

export {};
