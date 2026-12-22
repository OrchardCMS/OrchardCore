import { afterEach } from "vitest";
import { enableAutoUnmount } from "@vue/test-utils";

// Recent Node versions expose their own experimental 'localStorage' global, which is unusable (undefined or throwing)
// without '--localstorage-file' and hides the one of jsdom. Fall back to an in-memory storage in that case.
function hasUsableLocalStorage(): boolean {
    try {
        return typeof window.localStorage?.clear === "function";
    } catch {
        return false;
    }
}

if (!hasUsableLocalStorage()) {
    const data = new Map<string, string>();
    const storage = {
        get length() {
            return data.size;
        },
        key: (index: number) => Array.from(data.keys())[index] ?? null,
        getItem: (key: string) => data.get(String(key)) ?? null,
        setItem: (key: string, value: string) => {
            data.set(String(key), String(value));
        },
        removeItem: (key: string) => {
            data.delete(String(key));
        },
        clear: () => data.clear(),
    } as Storage;

    for (const target of [globalThis, window]) {
        Object.defineProperty(target, "localStorage", { value: storage, configurable: true, writable: true });
    }
}

// Unmount every wrapper after each test so component teardown hooks run (timers, listeners).
enableAutoUnmount(afterEach);

// The designer keeps per-browser preferences (panel width, collapsed panes); each test starts without them.
afterEach(() => window.localStorage.clear());

// Number labels follow the page's lang (formatNumber in runs/runOverlay.ts). The test page gets one, so the expected
// labels ("1,234 rows") do not depend on the locale of the machine running the tests.
document.documentElement.lang = "en-US";
