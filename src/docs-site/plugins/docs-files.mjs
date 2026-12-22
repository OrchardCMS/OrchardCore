import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';

export const SITE_DIR = path.dirname(path.dirname(fileURLToPath(import.meta.url)));
export const DOCS_DIR = path.join(path.dirname(SITE_DIR), 'docs');

const FRONT_MATTER = /^---\s*\n([\s\S]*?)\n---\s*\n/;
const HEADING = /^#\s+(.+?)\s*$/m;

/** Splits a page into its front matter, as text, and its body. */
export function splitPage(text) {
  const normalized = text.replace(/^\uFEFF/, '').replaceAll('\r\n', '\n');
  const match = normalized.match(FRONT_MATTER);

  return match ? {front: match[1], body: normalized.slice(match[0].length)} : {front: '', body: normalized};
}

/** Every file under a folder, as paths relative to it with forward slashes. */
export function listFiles(root, folder = '') {
  return fs.readdirSync(path.join(root, folder), {withFileTypes: true}).flatMap((entry) => {
    const relative = folder ? `${folder}/${entry.name}` : entry.name;

    if (entry.isDirectory()) {
      return ['node_modules', 'bin', 'obj'].includes(entry.name) || entry.name.startsWith('.') ? [] : listFiles(root, relative);
    }

    return [relative];
  });
}

/** Every Markdown page under a folder, as paths relative to it with forward slashes. */
export const listPages = (root) => listFiles(root).filter((file) => /\.mdx?$/.test(file));

/** The title of a page, without the module id of "Title (`OrchardCore.Title`)" headings. */
export function titleOf(meta, body, page) {
  if (typeof meta.title === 'string') {
    return meta.title;
  }

  const heading = body.match(HEADING);

  return heading ? heading[1].replace(/\s*\(`[^`]+`\)\s*$/, '').trim() : path.posix.basename(page).replace(/\.mdx?$/, '');
}

/** The docs folder a page file is in (the current docs or a version), and the page's path relative to it. */
export function locate(file) {
  const normalized = file.replaceAll('\\', '/');
  const versioned = normalized.match(/^(.*\/versioned_docs\/version-[^/]+)\/(.+)$/);

  if (versioned) {
    return {root: versioned[1], page: versioned[2]};
  }

  const root = DOCS_DIR.replaceAll('\\', '/');

  return normalized.startsWith(`${root}/`) ? {root, page: normalized.slice(root.length + 1)} : null;
}
