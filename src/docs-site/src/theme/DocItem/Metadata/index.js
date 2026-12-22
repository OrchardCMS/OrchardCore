import React from 'react';
import Head from '@docusaurus/Head';
import useDocusaurusContext from '@docusaurus/useDocusaurusContext';
import {PageMetadata} from '@docusaurus/theme-common';
import {useDoc, useDocVersionSuggestions, useDocsVersion} from '@docusaurus/plugin-content-docs/client';
import Metadata from '@theme-original/DocItem/Metadata';

const USER_MANUAL = 'user-manual/';

/**
 * Adds what search engines need to tell pages apart:
 *
 * - User manual pages say so in their title, since both manuals can have a page about the same feature;
 * - a page of an older version names the same page of the latest version as canonical, so results lead to the latest.
 */
export default function MetadataWrapper(props) {
  const {metadata} = useDoc();
  const isUserManual = metadata.id.startsWith(USER_MANUAL) && metadata.id !== `${USER_MANUAL}index`;

  return (
    <>
      <Metadata {...props} />
      {isUserManual && <PageMetadata title={`${metadata.title} - User manual`} />}
      <OlderVersionCanonical />
    </>
  );
}

function OlderVersionCanonical() {
  const {pluginId, isLast} = useDocsVersion();
  const {siteConfig} = useDocusaurusContext();
  const {latestDocSuggestion} = useDocVersionSuggestions(pluginId);

  if (isLast || !latestDocSuggestion) {
    return null;
  }

  // The suggestion's path comes without the slash that every address of the site ends with.
  const url = siteConfig.url + latestDocSuggestion.path.replace(/\/?$/, '/');

  return (
    <Head>
      <link rel="canonical" href={url} />
      <meta property="og:url" content={url} />
    </Head>
  );
}
