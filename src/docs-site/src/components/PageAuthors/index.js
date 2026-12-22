import React from 'react';
import {useDoc} from '@docusaurus/plugin-content-docs/client';
import styles from './styles.module.css';

/** The people who wrote the page, from its Git history (see plugins/git-authors.mjs). */
export default function PageAuthors() {
  const {frontMatter} = useDoc();
  const authors = frontMatter.page_authors ?? [];

  if (authors.length === 0) {
    return null;
  }

  return <p className={styles.authors}>Authors: {authors.join(', ')}</p>;
}
