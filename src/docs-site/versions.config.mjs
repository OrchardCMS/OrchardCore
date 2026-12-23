import fs from 'node:fs';
import path from 'node:path';
import {SITE_DIR} from './plugins/docs-files.mjs';

/**
 * The versions of the docs and their addresses. Read the Docs served every version under /en/<version>/, and those
 * addresses are kept:
 *
 * - /en/latest/ is src/docs, the version in development;
 * - /en/stable/ is the first version of versions.json, the current release;
 * - /en/2.2/, /en/2.1/, ... are the older ones.
 */
export const DOCS_BASE = 'en';

/** @type {string[]} */
export const releases = JSON.parse(fs.readFileSync(path.join(SITE_DIR, 'versions.json'), 'utf8'));

export const pathOf = (version) => (version === 'current' ? 'latest' : version === releases[0] ? 'stable' : version);

// Other addresses a version was published at. Its own number is added for the stable version, so /en/3.0/ always works.
const ALIASES = {
  current: ['main'],
  '3.0': ['v3.0.0', 'v3.0.1', '3.0.1-temp'],
};

const aliasesOf = (version) => [...(version === releases[0] ? [version] : []), ...(ALIASES[version] ?? [])];

/** The folders of the site a version is served from: its own, and those of its other addresses. */
export const foldersOf = (version) => [pathOf(version), ...aliasesOf(version)].map((folder) => `${DOCS_BASE}/${folder}`);

/** The `versions` option of the docs plugin. */
export const versionOptions = Object.fromEntries([
  ['current', {label: 'Latest (preview)', path: 'latest', banner: 'none'}],
  ...releases.map((version, index) => [
    version,
    {
      label: index === 0 ? `${version} (stable)` : version,
      path: pathOf(version),
      // The stable version is the one most sites run: only the versions before it are out of date.
      banner: index === 0 ? 'none' : 'unmaintained',
    },
  ]),
]);

/** Pages that moved, per version: {"<version>": {"old/page.md": "new/page.md"}}. */
const moved = JSON.parse(fs.readFileSync(path.join(SITE_DIR, 'redirects.json'), 'utf8'));

const urlOf = (version, page) =>
  `/${DOCS_BASE}/${pathOf(version)}/${page.replace(/\.mdx?$/, '').replace(/(^|\/)(README|index)$/, '$1')}`.replace(/([^/])$/, '$1/');

/**
 * The redirects of the pages that moved.
 * @param {string[]} versions The versions that are built.
 */
export function movedPages(versions) {
  return versions.flatMap((version) =>
    Object.entries(moved[version] ?? {}).map(([from, to]) => ({from: urlOf(version, from), to: urlOf(version, to)})),
  );
}

/** The other addresses of a page, for the versions that have more than one. */
export function aliasesOfUrl(url) {
  for (const version of ['current', ...releases]) {
    const root = `/${DOCS_BASE}/${pathOf(version)}/`;

    if (url.startsWith(root)) {
      return aliasesOf(version).map((alias) => `/${DOCS_BASE}/${alias}/${url.slice(root.length)}`);
    }
  }

  return [];
}
