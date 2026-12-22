import fs from 'node:fs';
import path from 'node:path';
import yaml from 'js-yaml';
import {fromMarkdown} from 'mdast-util-from-markdown';
import {toString} from 'mdast-util-to-string';
import {listPages, locate, splitPage, titleOf} from './docs-files.mjs';

/**
 * Links the User Manual and the Technical Manual to each other.
 *
 * Every User Manual page lists the Technical Manual pages it relates to in its front matter:
 *
 *     technical_manual:
 *       - reference/modules/Users/README.md
 *
 * From that list, the plugin:
 *
 * - appends a "For developers and IT" box to the User Manual page, linking to those Technical Manual pages;
 * - adds a box to each of those Technical Manual pages, after its first paragraph, linking back to every User Manual page
 *   that lists it. A User Manual page opts out of these back-links with `backlink: false`; section landing pages and
 *   general pages always do;
 * - adds a "Missing a menu or a button?" line under the Menu / Permission / Feature table of User Manual pages.
 *
 * The links are only written once, in the User Manual front matter, so the two manuals never drift apart.
 */

const USER_MANUAL = 'user-manual/';
const ROLES_PAGE = 'user-manual/getting-started/roles-and-permissions.md';

// General User Manual pages that would only add noise as back-links on technical pages.
const NO_BACKLINK = new Set([
  'user-manual/index.md',
  'user-manual/glossary.md',
  'user-manual/troubleshooting.md',
  ROLES_PAGE,
  'user-manual/getting-started/training-paths.md',
  'user-manual/getting-started/features.md',
]);

// Technical Manual page kinds, by path prefix, shown next to each link.
const KINDS = [
  ['reference/modules/', 'module reference'],
  ['reference/', 'reference'],
  ['guides/', 'guide'],
  ['topics/', 'topic'],
  ['getting-started/', 'getting started'],
];

const manuals = new Map();

function readManuals(root) {
  const titles = new Map();
  const backlinks = new Map();

  for (const page of listPages(root)) {
    const {front, body} = splitPage(fs.readFileSync(path.join(root, page), 'utf8'));
    const meta = front ? yaml.load(front) ?? {} : {};
    titles.set(page, titleOf(meta, body, page));

    if (!page.startsWith(USER_MANUAL) || NO_BACKLINK.has(page) || page.endsWith('/index.md') || meta.backlink === false) {
      continue;
    }

    for (const target of new Set(meta.technical_manual ?? [])) {
      backlinks.set(target, [...(backlinks.get(target) ?? []), page]);
    }
  }

  for (const pages of backlinks.values()) {
    pages.sort((a, b) => titles.get(a).localeCompare(titles.get(b)));
  }

  return {titles, backlinks};
}

// The other pages only matter to this one through their titles and front matter. A development server reads them once.
function manualsOf(root) {
  if (!manuals.has(root)) {
    manuals.set(root, readManuals(root));
  }

  return manuals.get(root);
}

const linkTo = (from, to) => {
  const relative = path.posix.relative(path.posix.dirname(from), to);

  return relative.startsWith('.') ? relative : `./${relative}`;
};
const text = (value) => ({type: 'text', value});
const link = (from, to, title) => ({type: 'link', url: linkTo(from, to), children: fromMarkdown(title).children[0]?.children ?? [text(title)]});
const paragraph = (...children) => ({type: 'paragraph', children});

// Search leaves out what is inside .oc-crosslink, so results show the page's own text.
const box = (type, title, ...children) => ({
  type: 'ocCrosslink',
  data: {hName: 'div', hProperties: {className: ['oc-crosslink']}},
  children: [{type: 'admonition', data: {hName: 'admonition', hProperties: {type, title}}, children}],
});

export default function remarkManuals() {
  return (tree, file) => {
    const location = locate(file.path);

    if (!location) {
      return;
    }

    const {root, page} = location;
    const {titles, backlinks} = manualsOf(root);

    if (page.startsWith(USER_MANUAL)) {
      addAccessNote(tree, page);

      const targets = [...new Set(file.data.frontMatter?.technical_manual ?? [])];
      const missing = targets.filter((target) => !titles.has(target));

      if (missing.length > 0) {
        file.fail(`"technical_manual" lists pages that don't exist: ${missing.join(', ')}.`);
      }

      if (targets.length > 0) {
        tree.children.push(
          box(
            'info',
            'For developers and IT',
            paragraph(text('The Technical Manual explains how to install, configure and extend what this page describes:')),
            {
              type: 'list',
              ordered: false,
              spread: false,
              children: targets.map((target) => {
                const kind = KINDS.find(([prefix]) => target.startsWith(prefix))?.[1];

                return {
                  type: 'listItem',
                  spread: false,
                  children: [paragraph(link(page, target, titles.get(target)), text(kind ? ` (${kind})` : ''))],
                };
              }),
            },
          ),
        );
      }

      return;
    }

    const sources = backlinks.get(page);

    if (!sources) {
      return;
    }

    const links = sources.flatMap((source, index) => [...(index > 0 ? [text(', ')] : []), link(page, source, titles.get(source))]);
    const node = box(
      'tip',
      'Using this from the admin screens?',
      paragraph(text('The User Manual explains it step by step, without code: '), ...links, text('.')),
    );

    // Keep the page heading and its first paragraph first.
    const heading = tree.children.findIndex((child) => child.type === 'heading' && child.depth === 1);
    const next = tree.children[heading + 1];
    tree.children.splice(heading + 1 + (heading >= 0 && next?.type === 'paragraph' ? 1 : 0), 0, node);
  };
}

function addAccessNote(tree, page) {
  if (page === ROLES_PAGE) {
    return;
  }

  const index = tree.children.findIndex(
    (child) => child.type === 'table' && child.children.some((row) => row.children[0]?.children[0]?.type === 'strong' && toString(row.children[0]) === 'Permission'),
  );

  if (index < 0) {
    return;
  }

  tree.children.splice(index + 1, 0, {
    ...paragraph(
      text("Missing a menu or a button? It depends on the features turned on for your site and on your role's permissions: see "),
      link(page, ROLES_PAGE, 'Roles and permissions'),
      text('.'),
    ),
    data: {hProperties: {className: ['oc-access-note']}},
  });
}
