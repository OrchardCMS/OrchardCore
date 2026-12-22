import {useEffect, useState} from 'react';

/**
 * Completes the roles of the search box, whose component follows an older version of ARIA: only the results are in the
 * list the box controls, not the "See all results" link under them. Returns the message that announces the results.
 */
export default function useAccessibleResults(ref) {
  const [status, setStatus] = useState('');

  useEffect(() => {
    const root = ref.current;
    let id = '';

    const update = () => {
      const input = root.querySelector('input[role="combobox"]');
      const menu = root.querySelector('[class*="dropdownMenu"]');
      root.querySelector('[class*="searchClearButton"]')?.setAttribute('aria-label', 'Clear search');

      if (!input || !menu) {
        return;
      }

      if (menu.id) {
        ({id} = menu);
        menu.removeAttribute('id');
        menu.removeAttribute('role');
        input.setAttribute('aria-controls', id);
        input.removeAttribute('aria-owns');
      }

      const list = menu.querySelector('[class*="suggestions"]');

      if (list && list.id !== id) {
        list.id = id;
        list.setAttribute('role', 'listbox');
        list.setAttribute('aria-label', 'Search results');
      }

      const count = menu.querySelectorAll('[role="option"]').length;
      const isEmpty = count === 0 && menu.querySelector('[class*="empty"], [class*="noResults"]') !== null;
      setStatus(input.value === '' ? '' : count > 0 ? `${count} ${count === 1 ? 'result' : 'results'}. Use the arrow keys to choose one.` : isEmpty ? 'No results.' : '');
    };

    const observer = new MutationObserver(update);
    observer.observe(root.querySelector('.navbar__search') ?? root, {childList: true, subtree: true});
    update();

    return () => observer.disconnect();
  }, [ref]);

  return status;
}
