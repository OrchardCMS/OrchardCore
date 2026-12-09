declare const bootstrap: typeof import('bootstrap');

const actionMenuSelector = '.admin-list-actions-menu, .action-bar-menu';
const toggleSelector = '[data-bs-toggle="dropdown"]';

type DropdownHideEvent = Event & { clickEvent?: MouseEvent };

// Bootstrap closes every open dropdown on a click, including the ancestors of a nested toggle.
document.addEventListener('hide.bs.dropdown', (event: DropdownHideEvent) => {
    const toggle = event.target;
    const target = event.clickEvent?.target;

    if (!(toggle instanceof HTMLElement) || !toggle.closest(actionMenuSelector) || !(target instanceof Element)) {
        return;
    }

    const nestedToggle = target.closest(toggleSelector);
    const menu = toggle.parentElement?.querySelector(':scope > .dropdown-menu');

    if (nestedToggle && menu?.contains(nestedToggle)) {
        event.preventDefault();
    }
});

document.addEventListener('hidden.bs.dropdown', event => {
    const toggle = event.target;

    if (!(toggle instanceof HTMLElement) || !toggle.closest(actionMenuSelector)) {
        return;
    }

    const menu = toggle.parentElement?.querySelector(':scope > .dropdown-menu');
    menu?.querySelectorAll<HTMLElement>(`${toggleSelector}[aria-expanded="true"]`).forEach(child => {
        bootstrap.Dropdown.getInstance(child)?.hide();
    });
});

// Expanding an inline submenu changes the size and potentially the placement of its outer menu.
for (const eventName of ['shown.bs.dropdown', 'hidden.bs.dropdown']) {
    document.addEventListener(eventName, event => {
        const toggle = event.target;

        if (!(toggle instanceof HTMLElement) || !toggle.closest(actionMenuSelector)) {
            return;
        }

        let menu = toggle.closest('.dropdown-menu');
        while (menu) {
            const parentToggle = menu.parentElement?.querySelector<HTMLElement>(`:scope > ${toggleSelector}`);
            if (parentToggle) {
                bootstrap.Dropdown.getInstance(parentToggle)?.update();
            }
            menu = menu.parentElement?.closest('.dropdown-menu') ?? null;
        }
    });
}

// The top bar is fixed, so a menu that flips above its toggle and does not fit would end up under the top bar,
// where nothing in it can be clicked and the page cannot be scrolled to reveal it. Keep the top bar out of the
// area Popper considers free: when a menu fits neither above nor below, it stays below and the page scrolls.
type PopperModifier = { name: string; options?: Record<string, unknown> };
type PopperConfig = { modifiers?: PopperModifier[] };

function getFixedTopBarHeight(): number {
    const topBar = document.querySelector<HTMLElement>('.ta-navbar-top');

    return topBar && getComputedStyle(topBar).position === 'fixed' ? topBar.getBoundingClientRect().bottom : 0;
}

const dropdownDefaults = bootstrap.Dropdown.Default as { popperConfig: ((defaults: PopperConfig) => PopperConfig) | null };

if (dropdownDefaults.popperConfig == null) {
    dropdownDefaults.popperConfig = (defaults: PopperConfig) => {
        const top = getFixedTopBarHeight();
        const modifiers = (defaults.modifiers ?? []).filter(modifier => modifier.name !== 'flip' && modifier.name !== 'preventOverflow');
        const find = (name: string) => defaults.modifiers?.find(modifier => modifier.name === name);

        return {
            ...defaults,
            modifiers: [
                ...modifiers,
                { ...find('flip'), name: 'flip', options: { ...find('flip')?.options, padding: { top } } },
                { ...find('preventOverflow'), name: 'preventOverflow', options: { ...find('preventOverflow')?.options, padding: { top } } },
            ],
        };
    };
}

export {};
