import { setCompactExplicit, getAdminPreferences, setAdminPreferences, persistAdminPreferences } from '../adminPreferences';
import { getTenantName, getAdminPrefix } from '@orchardcore/bloom/helpers/globals';

let menuInitialized = false;

// The menu item selected by the navigation that opened the page, once it is known.
let resolvedNavHash: string | null | undefined;

// Below this width the menu is rendered as an off canvas drawer instead of a sidebar.
const mobileQuery = '(max-width: 767.98px)';
const sidebarOpenClass = 'ta-sidebar-open';
const compactClass = 'left-sidebar-compact';

const isMobile = () => window.matchMedia(mobileQuery).matches;

const isCompact = () => document.body.classList.contains(compactClass) && !isMobile();

// 'persistent': every section keeps the state the user left it in, from page to page.
// 'focused': only the section of the current page is open, and opening a section closes
// the others at the same level. Chosen in the admin settings.
const isFocused = () => document.getElementById('left-nav')?.dataset.menuBehavior === 'focused';

// The menu item to select on the page being opened, recorded when the user follows a link or
// submits a form, and read once by the next page.
interface NavigationContext {
    hash: string;
    // The URL being opened, its path and query string, lower cased.
    destination: string;
    // A form can add a query string (GET) or render its result at a URL of its own, so only
    // its path is compared.
    pathOnly: boolean;
    createdAt: number;
}

// Only cleans up a record left by a navigation that never happened, e.g. a download link: the
// record is read once by the next page, and only applies to the page it was recorded for.
const navigationContextLifetime = 2 * 60 * 1000;

// The menu item selected on a page is kept in its history entry, for Back, Forward and Reload.
const historyStateKey = 'adminNavHash';

const getNavigationContextStorageKey = () => `${getTenantName()}-navigationContext`;

const normalizePath = (path: string) => path.replace(/\/+$/, '').toLowerCase();

const getDestination = (url: URL, pathOnly: boolean) =>
    normalizePath(url.pathname) + (pathOnly ? '' : url.search.toLowerCase());

const isAdminUrl = (url: URL) => {
    if (url.origin !== window.location.origin) {
        return false;
    }

    const adminPrefix = normalizePath(getAdminPrefix());
    const path = normalizePath(url.pathname);

    return path === adminPrefix || path.startsWith(adminPrefix + '/');
};

const isAdminRoot = () =>
    normalizePath(window.location.pathname) === normalizePath(getAdminPrefix());

const storeNavigationContext = (context: NavigationContext | null) => {
    try {
        if (context === null) {
            sessionStorage.removeItem(getNavigationContextStorageKey());
        } else {
            sessionStorage.setItem(getNavigationContextStorageKey(), JSON.stringify(context));
        }
    } catch (error) {
        console.error('Error storing the navigation context', error);
    }
};

// Reads the record and removes it, so that it never applies to more than one page.
const takeNavigationContext = (): NavigationContext | null => {
    try {
        const value = sessionStorage.getItem(getNavigationContextStorageKey());
        sessionStorage.removeItem(getNavigationContextStorageKey());

        return value ? JSON.parse(value) as NavigationContext : null;
    } catch (error) {
        console.error('Error reading the navigation context', error);
        return null;
    }
};

const getNavigationTiming = () =>
    performance.getEntriesByType?.('navigation')[0] as PerformanceNavigationTiming | undefined;

// The record applies to the page it was recorded for. A page reached through a redirect, e.g.
// after a form is saved, can't be compared to it, it is the end of the navigation that was just
// recorded.
const matchesCurrentPage = (context: NavigationContext) => {
    if (typeof context.hash !== 'string' || typeof context.destination !== 'string') {
        return false;
    }

    const age = Date.now() - context.createdAt;

    if (!(age >= 0 && age <= navigationContextLifetime)) {
        return false;
    }

    if (context.destination === getDestination(new URL(window.location.href), context.pathOnly)) {
        return true;
    }

    return (getNavigationTiming()?.redirectCount ?? 0) > 0;
};

const getHistoryNavHash = (): string | null => {
    const state = history.state as Record<string, unknown> | null;
    const hash = state && typeof state === 'object' ? state[historyStateKey] : null;

    return typeof hash === 'string' ? hash : null;
};

const setHistoryNavHash = (hash: string | null) => {
    const state = history.state as Record<string, unknown> | null;

    // A page that keeps a value of its own in its history entry is left alone.
    if (state !== null && typeof state !== 'object') {
        return;
    }

    try {
        history.replaceState({ ...(state ?? {}), [historyStateKey]: hash }, '');
    } catch (error) {
        console.error('Error storing the selected navigation hash', error);
    }
};

// The menu item whose URL is the return URL of the page, e.g. the list an editor was opened from.
// Used when nothing tells how the page was opened, before falling back to the server selection.
const getReturnUrlNavHash = (navLinks: HTMLAnchorElement[]) => {
    const returnUrl = new URLSearchParams(window.location.search).get('returnUrl');

    if (!returnUrl) {
        return null;
    }

    const url = new URL(returnUrl, window.location.href);

    if (!isAdminUrl(url)) {
        return null;
    }

    const destination = getDestination(url, false);

    return navLinks.find(link =>
        getDestination(new URL(link.getAttribute('href') ?? '', window.location.href), false) === destination)
        ?.dataset.adminHash ?? null;
};

// The menu item to select instead of the one the server selected, if any. When the page is
// opened again from the history, it gets the item it had. When it is opened by following a link
// or submitting a form of the admin, it gets the item recorded then. Otherwise, e.g. a typed
// URL, a bookmark or a link opened in another tab, see getReturnUrlNavHash.
const resolveSelectedNavHash = () => {
    const context = takeNavigationContext();
    const navigationType = getNavigationTiming()?.type;

    if (navigationType === 'back_forward' || navigationType === 'reload') {
        return getHistoryNavHash();
    }

    return context && matchesCurrentPage(context) ? context.hash : null;
};

const getSelectedNavHashFromDom = (nav: HTMLElement): string | null => {
    const activeItems = Array.from(nav.querySelectorAll<HTMLLIElement>("li.active"));
    const deepestLi = activeItems[activeItems.length - 1];

    return deepestLi
        ?.querySelector<HTMLAnchorElement>("a[data-admin-hash]")
        ?.dataset.adminHash ?? null;
};

// Shows or hides a collapsible list, keeping the state of the elements toggling it in sync.
const setExpanded = (collapsible: HTMLElement, expanded: boolean) => {
    collapsible.classList.toggle('show', expanded);

    if (!collapsible.id) {
        return;
    }

    document.querySelectorAll(`[data-bs-target="#${collapsible.id}"]`)
        .forEach((toggle) => toggle.setAttribute('aria-expanded', String(expanded)));
};

// Marks the selected item and its ancestors, and opens what holds it so that the
// current page is always visible. When the menu is persistent nothing else changes,
// the rest of the menu stays the way the user left it. When it is focused, every
// other section is closed.
const applySelectedNavLink = (nav: HTMLElement, selectedLink: HTMLElement) => {
    nav.querySelectorAll('li.active').forEach(li => li.classList.remove('active'));
    nav.querySelectorAll('li.current').forEach(li => li.classList.remove('current'));

    if (isFocused()) {
        nav.querySelectorAll<HTMLElement>('ul.collapse.show').forEach(ul => setExpanded(ul, false));
    }

    let currentItem = selectedLink.closest('li');
    let isDeepest = true;

    while (currentItem) {
        currentItem.classList.add('active');

        if (isDeepest) {
            currentItem.classList.add('current');
            isDeepest = false;
        } else {
            const childMenu = currentItem.querySelector<HTMLElement>(':scope > figure > ul.collapse');
            if (childMenu) {
                setExpanded(childMenu, true);
            }
        }

        currentItem = currentItem.parentElement?.closest('li') ?? null;
    }
};

const getPathSegments = (path: string) => path
    .split('/')
    .filter(segment => segment.length > 0)
    .map(segment => segment.toLowerCase());

const getLinkPathSegments = (link: HTMLElement) =>
    getPathSegments(new URL(link.getAttribute('href') ?? '', window.location.href).pathname);

const countLeadingMatchingSegments = (left: string[], right: string[]) => {
    let count = 0;

    while (count < left.length && count < right.length && left[count] === right[count]) {
        count++;
    }

    return count;
};

// Whether a URL belongs to the same part of the admin as a menu item: it shares more than the
// admin prefix with the item's URL, the tenant prefix included.
const isInSectionOf = (url: URL, link: HTMLElement) => {
    const adminPrefixLength = getPathSegments(getAdminPrefix()).length;

    return countLeadingMatchingSegments(getPathSegments(url.pathname), getLinkPathSegments(link)) > adminPrefixLength;
};

const getNavLinks = (nav: HTMLElement) =>
    Array.from(nav.querySelectorAll<HTMLAnchorElement>('a[data-admin-hash]'));

// The menu item a link of the page leads to. It keeps the item of the current page, so that
// the pages reached from it, e.g. the editor of an item of a list, stay under it. A link to the
// exact URL of another menu item, in another part of the admin, selects that item instead.
const getNavHashForPageLink = (nav: HTMLElement, url: URL) => {
    const currentHash = getSelectedNavHashFromDom(nav);
    const navLinks = getNavLinks(nav);
    const currentLink = navLinks.find(link => link.dataset.adminHash === currentHash);
    const destination = getDestination(url, false);
    const matchingLink = navLinks.find(link =>
        getDestination(new URL(link.getAttribute('href') ?? '', window.location.href), false) === destination);

    if (matchingLink?.dataset.adminHash && (!currentLink || !isInSectionOf(url, currentLink))) {
        return matchingLink.dataset.adminHash;
    }

    return currentHash;
};

const recordLinkNavigation = (event: MouseEvent) => {
    // A link opened in another tab or window keeps the selection the server gives it.
    if (event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) {
        return;
    }

    const anchor = (event.target as Element | null)?.closest<HTMLAnchorElement>('a[href]');
    const nav = document.getElementById('left-nav');

    if (!anchor || !nav || anchor.hasAttribute('download') || (anchor.target && anchor.target !== '_self')) {
        return;
    }

    const url = new URL(anchor.href, window.location.href);

    // A link to an anchor of the same page doesn't open another page.
    if (!isAdminUrl(url) || (url.hash && getDestination(url, false) === getDestination(new URL(window.location.href), false))) {
        return;
    }

    // A menu item selects itself.
    const hash = nav.contains(anchor) && anchor.dataset.adminHash
        ? anchor.dataset.adminHash
        : getNavHashForPageLink(nav, url);

    storeNavigationContext(hash
        ? { hash, destination: getDestination(url, false), pathOnly: false, createdAt: Date.now() }
        : null);
};

// A form keeps the item of the current page, whether it is rendered again, e.g. to show
// validation errors, or redirects to another page, e.g. back to the list it was opened from.
const recordFormNavigation = (event: SubmitEvent) => {
    const form = event.target as HTMLFormElement | null;
    const nav = document.getElementById('left-nav');

    if (!(form instanceof HTMLFormElement) || !nav) {
        return;
    }

    const submitter = event.submitter as HTMLButtonElement | HTMLInputElement | null;
    const target = submitter?.getAttribute('formtarget') ?? form.getAttribute('target');

    if (target && target !== '_self') {
        return;
    }

    const action = submitter?.hasAttribute('formaction') ? submitter.formAction : form.action;
    const url = new URL(action || window.location.href, window.location.href);
    const hash = getSelectedNavHashFromDom(nav);

    storeNavigationContext(hash && isAdminUrl(url)
        ? { hash, destination: getDestination(url, true), pathOnly: true, createdAt: Date.now() }
        : null);
};

// Selects the menu item of the navigation the user made to open the page, and remembers it in
// the page's history entry. Returns false while the menu isn't rendered yet.
const applySelectedNavFromNavigationContext = () => {
    // The admin root has no menu item, the record is just dropped.
    if (isAdminRoot()) {
        takeNavigationContext();
        return true;
    }

    const nav = document.getElementById('left-nav');

    if (!nav) {
        return document.readyState === 'complete';
    }

    const navLinks = getNavLinks(nav);

    if (navLinks.length === 0) {
        return document.readyState === 'complete';
    }

    // The server marks the item of the current page as 'current'.
    const serverLink = nav.querySelector<HTMLAnchorElement>('li.current > figure > figcaption > a[data-admin-hash]');

    // Wait until the server-side selection is present (or loading has finished)
    // so we normalize once instead of repeatedly re-applying during incremental render.
    if (!serverLink && document.readyState !== 'complete') {
        return false;
    }

    // The record is read once, the menu can still be rendering.
    if (resolvedNavHash === undefined) {
        resolvedNavHash = resolveSelectedNavHash();
    }

    const selectedNavHash = resolvedNavHash ?? getReturnUrlNavHash(navLinks);
    const selectedLink = selectedNavHash
        ? navLinks.find(link => link.dataset.adminHash === selectedNavHash)
        : undefined;

    // The item may be further down the menu than what is rendered so far.
    if (!selectedLink && document.readyState !== 'complete'
        && (selectedNavHash || new URLSearchParams(window.location.search).has('returnUrl'))) {
        return false;
    }

    if (selectedLink && selectedLink !== serverLink) {
        applySelectedNavLink(nav, selectedLink);
    }

    setHistoryNavHash(getSelectedNavHashFromDom(nav));

    return true;
};

const getNavCollapsibles = () =>
    Array.from(document.querySelectorAll<HTMLElement>('#left-nav ul.collapse[id]'));

// The menu is rendered fully collapsed. Opens whatever holds the current page so that
// it is always reachable and, when the menu is persistent, what the user left open.
const applyNavStateFromPreferences = () => {
    const collapsibles = getNavCollapsibles();

    if (collapsibles.length === 0) {
        return document.readyState === 'complete';
    }

    const preferences = getAdminPreferences() as Record<string, unknown>;
    const expandedItems = !isFocused() && Array.isArray(preferences.expandedNavItems)
        ? preferences.expandedNavItems as string[]
        : [];

    collapsibles.forEach(collapsible => setExpanded(
        collapsible,
        expandedItems.includes(collapsible.id) || collapsible.querySelector('li.active') !== null));

    return document.readyState === 'complete';
};

// When focused, opening a section closes the other sections of the list it belongs to.
// Bootstrap does it on its own when a collapsible names that list as its parent.
const applyFocusedAccordion = () => {
    if (!isFocused()) {
        return;
    }

    getNavCollapsibles().forEach((collapsible) => {
        const list = collapsible.closest('li')?.parentElement;

        if (list?.id) {
            collapsible.setAttribute('data-bs-parent', `#${list.id}`);
        }
    });
};

// Records the section the user just opened or closed. It is done when the transition
// starts rather than when it ends, so that following a link right after opening a section
// does not lose it, and only for the section the user toggled, so that the section opened
// on its own for the current page is not remembered as one the user chose to open.
const persistNavState = (event: Event) => {
    // A focused menu forgets what was opened: leaving the stored state alone means a
    // persistent menu gets back exactly what it had, should the behavior be switched back.
    if (isFocused()) {
        return;
    }

    const toggled = (event.target as Element | null)?.id;

    if (!toggled) {
        return;
    }

    const preferences = getAdminPreferences() as Record<string, unknown>;
    const stored = Array.isArray(preferences.expandedNavItems) ? preferences.expandedNavItems as string[] : [];

    // Forget the sections the menu does not hold anymore.
    const existing = new Set(getNavCollapsibles().map(collapsible => collapsible.id));
    const expandedItems = new Set(stored.filter(id => existing.has(id)));

    if (event.type === 'show.bs.collapse') {
        expandedItems.add(toggled);
    } else {
        expandedItems.delete(toggled);
    }

    preferences.expandedNavItems = Array.from(expandedItems);
    setAdminPreferences(preferences);
};

// Off canvas menu, on small screens.
const setSidebarOpen = (open: boolean) => {
    document.body.classList.toggle(sidebarOpenClass, open);

    document.querySelectorAll('.ta-sidebar-toggler')
        .forEach(toggler => toggler.setAttribute('aria-expanded', String(open)));
};

// Compact menu flyouts. They are placed by script because the rail scrolls, which
// would otherwise clip them, and because they must stay inside the viewport.
const closeFlyouts = () => {
    document.querySelectorAll<HTMLElement>('#left-nav > ul > li.visible').forEach((item) => {
        item.classList.remove('visible');

        const flyout = item.querySelector<HTMLElement>(':scope > figure > ul');
        if (flyout) {
            flyout.removeAttribute('style');
        }
    });
};

const positionFlyout = (item: HTMLElement) => {
    const flyout = item.querySelector<HTMLElement>(':scope > figure > ul');
    const sidebar = document.getElementById('ta-left-sidebar');

    if (!flyout || !sidebar) {
        return;
    }

    const margin = 8;
    const sidebarRect = sidebar.getBoundingClientRect();
    const itemRect = item.getBoundingClientRect();
    const maxHeight = window.innerHeight - sidebarRect.top - margin;

    flyout.style.position = 'fixed';
    flyout.style.maxHeight = `${maxHeight}px`;

    if (document.documentElement.dir === 'rtl') {
        flyout.style.right = `${window.innerWidth - sidebarRect.left}px`;
    } else {
        flyout.style.left = `${sidebarRect.right}px`;
    }

    const top = Math.min(itemRect.top, window.innerHeight - margin - flyout.offsetHeight);
    flyout.style.top = `${Math.max(sidebarRect.top, top)}px`;
};

const openFlyout = (item: HTMLElement) => {
    if (item.classList.contains('visible')) {
        positionFlyout(item);
        return;
    }

    closeFlyouts();
    item.classList.add('visible');
    positionFlyout(item);
};

// While compact, clicking a group opens its flyout instead of collapsing it, so the
// collapse toggles are turned off and restored when the menu is expanded again.
const setGroupTogglesEnabled = (enabled: boolean) => {
    const selector = enabled
        ? '#left-nav > ul > li > figure > figcaption > [data-bs-toggle-disabled]'
        : '#left-nav > ul > li > figure > figcaption > [data-bs-toggle="collapse"]';

    document.querySelectorAll(selector).forEach((toggle) => {
        if (enabled) {
            toggle.setAttribute('data-bs-toggle', toggle.getAttribute('data-bs-toggle-disabled') ?? 'collapse');
            toggle.removeAttribute('data-bs-toggle-disabled');
        } else {
            toggle.setAttribute('data-bs-toggle-disabled', toggle.getAttribute('data-bs-toggle') ?? 'collapse');
            toggle.removeAttribute('data-bs-toggle');
        }
    });
};

// Applies the behavior matching the layout currently in use. The compact rail only
// exists on medium screens and up, below that the menu is an off canvas drawer where
// the groups keep collapsing as they do in the expanded sidebar.
const syncCompactState = () => {
    const compact = isCompact();

    setGroupTogglesEnabled(!compact);

    if (!compact) {
        closeFlyouts();
    }
};

const initializeMenu = () => {
    if (menuInitialized) {
        return;
    }

    menuInitialized = true;

    // The compact class is added by the user preferences loader before the page is rendered,
    // the rest of the compact behavior can only be applied once the menu exists.
    document.addEventListener('DOMContentLoaded', syncCompactState);

    document.querySelectorAll('span.title').forEach((el) => {
        const icon = el.previousElementSibling;
        if (icon?.classList.contains('icon')) {
            (icon as HTMLElement).title = el.textContent ?? '';
        }
    });

    document.querySelector('.leftbar-compactor')?.addEventListener('click', () => {
        if (document.body.classList.contains(compactClass)) {
            unSetCompactStatus();
        } else {
            setCompactStatus(true);
        }
    });

    document.querySelectorAll('.ta-sidebar-toggler').forEach((toggler) => {
        toggler.addEventListener('click', () => {
            setSidebarOpen(!document.body.classList.contains(sidebarOpenClass));
        });
    });

    document.querySelector('.ta-sidebar-backdrop')?.addEventListener('click', () => setSidebarOpen(false));

    document.addEventListener('keydown', (event) => {
        // Escape clears the menu filter, it must not close the menu holding it.
        if (event.key === 'Escape' && (event.target as Element)?.id !== 'filter') {
            setSidebarOpen(false);
            closeFlyouts();
        }
    });

    document.querySelectorAll<HTMLElement>('#left-nav > ul > li.has-items').forEach((item) => {
        item.addEventListener('mouseenter', () => {
            if (isCompact()) {
                openFlyout(item);
            }
        });

        item.addEventListener('mouseleave', () => {
            if (isCompact()) {
                closeFlyouts();
            }
        });

        item.addEventListener('focusin', () => {
            if (isCompact()) {
                openFlyout(item);
            }
        });

        item.addEventListener('click', () => {
            if (isCompact()) {
                openFlyout(item);
            }
        });
    });

    document.addEventListener('click', (event) => {
        if (!(event.target as Element)?.closest('#left-nav > ul > li.has-items')) {
            closeFlyouts();
        }
    });

    const leftNav = document.getElementById('left-nav');

    leftNav?.addEventListener('click', (event) => {
        const link = (event.target as Element)?.closest<HTMLElement>('a[data-admin-hash][href^="/"]');

        // On small screens the drawer covers the page, it has to make way for the page being opened.
        if (link && isMobile()) {
            setSidebarOpen(false);
        }
    });

    // Records the menu item of the page the user opens from this one, see resolveSelectedNavHash.
    document.addEventListener('click', recordLinkNavigation);
    document.addEventListener('submit', recordFormNavigation);

    applyFocusedAccordion();

    // Remember what the user opened and closed, at every level.
    const adminMenu = document.getElementById('adminMenu');

    adminMenu?.addEventListener('show.bs.collapse', persistNavState);
    adminMenu?.addEventListener('hide.bs.collapse', persistNavState);
};

const setCompactStatus = (explicit: boolean) => {
    document.body.classList.add(compactClass);
    syncCompactState();

    if (explicit === true) {
        setCompactExplicit(true);
    }

    persistAdminPreferences();
};

const unSetCompactStatus = () => {
    document.body.classList.remove(compactClass);
    syncCompactState();

    setCompactExplicit(false);
    persistAdminPreferences();
};

export {
    applyNavStateFromPreferences,
    applySelectedNavFromNavigationContext,
    initializeMenu,
    setCompactStatus,
    setSidebarOpen,
    syncCompactState,
    unSetCompactStatus,
};
