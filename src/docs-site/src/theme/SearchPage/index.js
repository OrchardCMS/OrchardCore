import React, {useEffect, useState} from 'react';
import {createPortal} from 'react-dom';
import {useHistory, useLocation} from '@docusaurus/router';
import SearchPage from '@theme-original/SearchPage';
import ManualScopes from '@site/src/components/ManualScopes';
import {scopeOf, searchContextOf} from '@site/src/components/searchScope';
import styles from './styles.module.css';

/** Replaces the drop-down that chooses what to search with the same checkboxes as the search box. */
export default function SearchPageWrapper(props) {
  const history = useHistory();
  const location = useLocation();
  const [slot, setSlot] = useState(null);
  const params = new URLSearchParams(location.search);
  // The page of an older version, which has one manual, comes with the version in its address.
  const hasManuals = !params.get('version');

  useEffect(() => {
    const parent = document.getElementById('context-selector')?.parentElement;
    parent?.classList.add(styles.slot);
    setSlot(parent ?? null);
  }, []);

  const onChange = (scope) => {
    const context = searchContextOf(scope);

    if (context) {
      params.set('ctx', context);
    } else {
      params.delete('ctx');
    }

    history.replace({search: params.toString()});
  };

  return (
    <>
      <SearchPage {...props} />
      {slot && hasManuals && createPortal(<ManualScopes scope={scopeOf(params.get('ctx'))} onChange={onChange} />, slot)}
    </>
  );
}
