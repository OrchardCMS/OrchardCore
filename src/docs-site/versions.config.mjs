import fs from 'node:fs';
import path from 'node:path';
import {SITE_DIR} from './scripts/docs-files.mjs';

/**
 * The versions of the docs and their addresses. Read the Docs served every version under /en/<version>/, and those
 * addresses are kept:
 *
 * - /en/latest/ is src/docs, the version in development;
 * - /en/stable/ is the first version of versions.json, the current release;
 * - /en/2.2/, /en/2.1/, ... are the older ones.
 */
/** @type {string[]} */
export const releases = JSON.parse(fs.readFileSync(path.join(SITE_DIR, 'versions.json'), 'utf8'));

/** The folder a version is served from, under /en/. */
export const folderOf = (version) => (version === 'latest' ? 'latest' : version === releases[0] ? 'stable' : version);

// Other addresses a version was published at. Its own number is added for the stable version, so /en/3.0/ always works.
const ALIASES = {
  latest: ['main'],
  '3.0': ['v3.0.0', 'v3.0.1', '3.0.1-temp'],
};

/** The other folders a version is served from, such as 3.0 for stable. */
export const aliasesOf = (version) => [...(version === releases[0] ? [version] : []), ...(ALIASES[version] ?? [])];
