// The top bar's full width toggle (a scheme's content width, see _layout.scss): switches the page to the whole width and
// back, and keeps the choice in the admin preferences, which TheAdmin-main.ts applies to the body before the page is
// drawn. The toggle shows only while the scheme in use sets a content width.
import { getAdminPreferences, setAdminPreferences } from '../adminPreferences';

const fluidClass = 'ta-content-fluid';

const syncPressed = (buttons: HTMLElement[]) => {
    const fluid = document.body.classList.contains(fluidClass);

    buttons.forEach(button => button.setAttribute('aria-pressed', fluid ? 'true' : 'false'));
};

document.addEventListener('DOMContentLoaded', () => {
    const buttons = Array.from(document.querySelectorAll<HTMLElement>('[data-ta-content-width-toggle]'));

    if (buttons.length === 0) {
        return;
    }

    syncPressed(buttons);

    buttons.forEach(button => button.addEventListener('click', () => {
        const fluid = document.body.classList.toggle(fluidClass);
        const preferences = getAdminPreferences();

        preferences.contentFluid = fluid;
        setAdminPreferences(preferences);
        syncPressed(buttons);
    }));
});
