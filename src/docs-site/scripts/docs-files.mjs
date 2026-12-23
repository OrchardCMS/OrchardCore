import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';

export const SITE_DIR = path.dirname(path.dirname(fileURLToPath(import.meta.url)));
export const DOCS_DIR = path.join(path.dirname(SITE_DIR), 'docs');

const FRONT_MATTER = /^---\s*\n([\s\S]*?)\n---\s*\n/;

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
