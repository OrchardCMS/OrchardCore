// The search of the docs: only the chosen manuals, with the user manual a little higher and the release notes lower.
(() => {
  const dialog = document.querySelector('dialog.search');
  const manuals = [...dialog.querySelectorAll('fieldset input')];
  const {base} = dialog.querySelector('[data-base]').dataset;
  // Every word starting with "a" or "to" matches these ones, which hides the pages about the others.
  const small = /\b(a|an|and|do|for|how|i|in|is|my|of|on|the|to|with)\b/gi;

  // The theme loads the search of Douze when the dialog opens for the first time. `load` always returns the same engine.
  document.head.addEventListener('load', async ({target}) => {
    if (!target.src?.endsWith('/search.js')) return;

    const engine = await window.DouzeSearch.load(`${base}index.json`);
    const {search} = engine;
    engine.search = (query, options) => search(query.replace(small, ' ').trim() || query, {
      filter: ({manual}) => manuals.length === 0 || manuals.some(({value, checked}) => checked && value === manual),
      boostDocument: (id, term, {url, manual}) => (url.includes('/releases/') ? 0.2 : manual === 'user' ? 1.3 : 1),
      ...options,
    });
  }, true);

  // Searches again when the choice changes.
  dialog.addEventListener('change', ({target}) => {
    if (manuals.includes(target)) dialog.querySelector('.douze-search__input')?.dispatchEvent(new Event('input'));
  });
})();
