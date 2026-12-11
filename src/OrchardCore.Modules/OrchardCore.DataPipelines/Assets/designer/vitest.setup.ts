import { afterEach } from "vitest";
import { enableAutoUnmount } from "@vue/test-utils";

// Unmount every wrapper after each test so component teardown hooks run (timers, listeners).
enableAutoUnmount(afterEach);

// The designer keeps per-browser preferences (panel width, collapsed panes); each test starts without them.
afterEach(() => window.localStorage.clear());

// Number labels follow the page's lang (formatNumber in runs/runOverlay.ts). The test page gets one, so the expected
// labels ("1,234 rows") do not depend on the locale of the machine running the tests.
document.documentElement.lang = "en-US";
