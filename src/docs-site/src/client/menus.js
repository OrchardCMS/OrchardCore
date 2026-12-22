/**
 * The menus of the header, such as the version menu, open when the pointer is over them. The Escape key closes them, also
 * while the pointer stays there (WCAG 2.2, 1.4.13). The theme opens them with the keyboard.
 */
if (typeof document !== 'undefined') {
  document.addEventListener('keydown', (event) => {
    if (event.key === 'Escape') {
      for (const menu of document.querySelectorAll('.navbar .dropdown:is(:hover, .dropdown--show)')) {
        if (menu.classList.contains('dropdown--show')) {
          // The theme closes an open menu when something else is clicked.
          document.body.dispatchEvent(new MouseEvent('mousedown', {bubbles: true}));
          menu.querySelector('[aria-haspopup]')?.focus();
        }

        if (menu.matches(':hover')) {
          menu.classList.add('oc-dismissed');
          menu.addEventListener('mouseleave', () => menu.classList.remove('oc-dismissed'), {once: true});
        }
      }
    } else if (event.key === 'Enter' || event.key === ' ') {
      event.target.closest?.('.navbar .dropdown')?.classList.remove('oc-dismissed');
    }
  });
}
