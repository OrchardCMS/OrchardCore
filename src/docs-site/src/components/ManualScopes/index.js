import React from 'react';
import clsx from 'clsx';
import {toggleManual} from '@site/src/components/searchScope';
import styles from './styles.module.css';

const MANUALS = [
  ['user', 'User manual'],
  ['technical', 'Technical manual'],
];

/** The checkboxes that choose the manuals to search. */
export default function ManualScopes({scope, onChange, className}) {
  return (
    <div className={clsx(styles.scopes, className)} role="group" aria-label="Search in">
      <span className={styles.label}>Search in</span>
      {MANUALS.map(([key, label]) => (
        <label key={key} className={styles.scope}>
          <input type="checkbox" name={`search-${key}`} checked={scope[key]} onChange={(event) => onChange(toggleManual(scope, key, event.target.checked))} />
          {label}
        </label>
      ))}
    </div>
  );
}
