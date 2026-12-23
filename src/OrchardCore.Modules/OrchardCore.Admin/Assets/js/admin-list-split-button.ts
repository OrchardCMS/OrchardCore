const eligibleAction = ':is(a.btn[href], button.btn):not(:disabled, .disabled, [aria-disabled="true"], [hidden], [data-bs-toggle="dropdown"])';
const buttonVariant = /^btn-(outline-)?(primary|secondary|success|danger|warning|info|light|dark)$/;

for (const actions of document.querySelectorAll<HTMLElement>('[data-admin-list-split-button="true"]')) {
    const toggle = actions.querySelector<HTMLButtonElement>(':scope > button[data-bs-toggle="dropdown"]');
    const menu = actions.querySelector<HTMLElement>(':scope > .dropdown-menu');
    const primary = menu?.querySelector<HTMLElement>(':scope > .admin-list-actions-primary');

    if (!toggle || !menu || !primary) {
        continue;
    }

    const candidates = Array.from(primary.querySelectorAll<HTMLElement>(`:scope > ${eligibleAction}`));
    const defaultAction = candidates.find(action => action.hasAttribute('data-admin-list-default-action'))
        ?? candidates.find(action => action.classList.contains('edit'))
        ?? candidates.find(action => !action.matches('.btn-danger, .btn-outline-danger, [data-url-af]'));

    if (defaultAction) {
        const group = document.createElement('div');
        group.className = 'btn-group admin-list-actions-split-button';
        toggle.before(group);
        group.append(defaultAction, toggle, menu);

        toggle.classList.add('dropdown-toggle', 'dropdown-toggle-split');
        const variant = Array.from(defaultAction.classList).find(name => buttonVariant.test(name));
        if (variant) {
            toggle.classList.replace('btn-outline-secondary', variant);
        }
        toggle.querySelector('i')?.remove();
    }

    for (const action of primary.querySelectorAll<HTMLElement>(`:scope > ${eligibleAction}`)) {
        action.classList.add('dropdown-item');
    }

    if (!primary.children.length && !primary.textContent?.trim()) {
        menu.querySelector(':scope > .dropdown-divider')?.remove();
        primary.remove();
    }

    if (!menu.children.length && !menu.textContent?.trim()) {
        if (defaultAction) {
            actions.replaceChildren(defaultAction);
        } else {
            actions.remove();
        }
    }
}