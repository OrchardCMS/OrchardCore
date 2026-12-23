import React, {useEffect, useRef, useState} from 'react';
import {useActivePlugin, useActiveVersion} from '@docusaurus/plugin-content-docs/client';
import SearchBar from '@theme-original/SearchBar';
import ManualScopes from '@site/src/components/ManualScopes';
import {BOTH_MANUALS, searchContextOf} from '@site/src/components/searchScope';
import useAccessibleResults from './useAccessibleResults';
import styles from './styles.module.css';

const STORAGE_KEY = 'oc-search-manuals';

function readScope() {
  try {
    const value = JSON.parse(window.localStorage.getItem(STORAGE_KEY));

    return value && (value.user || value.technical) ? {user: Boolean(value.user), technical: Boolean(value.technical)} : BOTH_MANUALS;
  } catch {
    // Storage can be unavailable, for example in a private window.
    return BOTH_MANUALS;
  }
}

/**
 * Adds the choice of the manuals to search under the search box. It's kept in the browser. The search plugin is patched
 * (patches/@easyops-cn+docusaurus-search-local+*.patch) to take the search context as a property.
 */
export default function SearchBarWrapper(props) {
  const activeVersion = useActiveVersion(useActivePlugin()?.pluginId);
  // Versions before 4.0 have one manual.
  const hasManuals = !activeVersion || activeVersion.isLast;
  const [scope, setScope] = useState(BOTH_MANUALS);
  const ref = useRef(null);
  const status = useAccessibleResults(ref);

  useEffect(() => setScope(readScope()), []);

  const onChange = (next) => {
    setScope(next);

    try {
      window.localStorage.setItem(STORAGE_KEY, JSON.stringify(next));
    } catch {
      // The choice then lasts for this visit only.
    }
  };

  // The choice of the manuals opens with the focus, so Escape closes it.
  const onKeyDown = (event) => {
    if (event.key === 'Escape') {
      document.activeElement?.blur();
    }
  };

  return (
    <div ref={ref} className={styles.search} onKeyDown={onKeyDown}>
      <SearchBar {...props} searchContextOverride={hasManuals ? searchContextOf(scope) : ''} />
      <span className={styles.status} role="status">
        {status}
      </span>
      {hasManuals && <ManualScopes className={styles.scopes} scope={scope} onChange={onChange} />}
    </div>
  );
}
