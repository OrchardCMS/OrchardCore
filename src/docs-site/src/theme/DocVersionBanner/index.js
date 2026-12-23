import React from 'react';
import clsx from 'clsx';
import Link from '@docusaurus/Link';
import {useDocsPreferredVersion, useDocsVersion, useDoc, useVersions} from '@docusaurus/plugin-content-docs/client';
import {ThemeClassNames} from '@docusaurus/theme-common';

/**
 * Tells readers of an older version so, and links to the same page of the stable version. The banner of the theme links
 * to the version in development, which most sites don't run.
 */
export default function DocVersionBanner({className}) {
  const {banner, label, pluginId} = useDocsVersion();

  return banner ? <Banner className={className} label={label} pluginId={pluginId} /> : null;
}

function Banner({className, label, pluginId}) {
  const {metadata} = useDoc();
  const {savePreferredVersionName} = useDocsPreferredVersion(pluginId);
  // The versions are in the order of versions.json, after the current docs.
  const stable = useVersions(pluginId).find(({name}) => name !== 'current');
  const samePage = stable.docs.find(({id}) => id === metadata.id);
  const page = samePage ?? stable.docs.find(({id}) => id === stable.mainDocId);

  return (
    <div className={clsx(className, ThemeClassNames.docs.docVersionBanner, 'alert alert--warning margin-bottom--md')} role="alert">
      This is the documentation of Orchard Core <b>{label}</b>, an older version. See{' '}
      <Link to={page.path} onClick={() => savePreferredVersionName(stable.name)}>
        {samePage ? 'this page' : 'the documentation'} for {stable.label}
      </Link>
      .
    </div>
  );
}
