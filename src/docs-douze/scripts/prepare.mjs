/**
 * Writes the source of the Douze site: `node scripts/prepare.mjs [--versions latest,3.0] [--watch]`.
 *
 * It copies the docs, `../docs` and the older versions of `../docs-site/versioned_docs`, to `_content/en/<version>/`, and
 * the navigation, versions and redirects to `_data/`. Both folders are generated: nothing in `src/docs` is changed.
 *
 * What it changes in a page is what a real move to Douze has to change, or to get from Douze, and `_report.json` counts it:
 *
 * - README.md is named index.md, since Douze has no other name for the index of a folder;
 * - images and files are linked by their address, since Douze only rewrites the links to .md files;
 * - headings whose id would differ from the published one get it explicitly;
 * - a second `#` heading becomes `##`;
 * - what comes from the other pages or from Git (links between the manuals, authors, dates) is added to the front matter.
 */
import {Buffer} from 'node:buffer';
import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import {parseArgs} from 'node:util';
import {listFiles, splitPage} from '../../docs-site/plugins/docs-files.mjs';
import {readHistory} from '../../docs-site/plugins/git-authors.mjs';
import currentSidebars from '../../docs-site/sidebars.mjs';
import {foldersOf} from '../../docs-site/versions.config.mjs';

const {values: options} = parseArgs({options: {versions: {type: 'string'}, watch: {type: 'boolean'}}});
const HERE = path.dirname(path.dirname(fileURLToPath(import.meta.url)));
const DOCS = path.join(HERE, '../docs');
const SITE = path.join(HERE, '../docs-site');
const CONTENT = path.join(HERE, '_content');
const DATA = path.join(HERE, '_data');
const ASSETS = /\.(ai|gif|html|jpe?g|pdf|png|stl|svg|ttf|txt|webp|yml|3mf)$/i;
/** The other addresses of a version, such as /en/3.0/ for /en/stable/. */
const aliasesOf = (version) => foldersOf(version).slice(1).map((folder) => folder.slice('en/'.length));
const LATEST = {name: 'latest', label: 'Latest (preview)', folder: 'latest', source: DOCS, redirects: 'current', aliases: aliasesOf('current')};

const readJson = (file) => JSON.parse(fs.readFileSync(file, 'utf8'));
const releases = readJson(path.join(SITE, 'versions.json'));
const allVersions = [
  LATEST,
  ...releases.map((name, index) => ({
    name,
    label: index === 0 ? `${name} (stable)` : name,
    folder: index === 0 ? 'stable' : name,
    source: path.join(SITE, 'versioned_docs', `version-${name}`),
    redirects: name,
    stable: index === 0,
    old: index > 0,
    aliases: aliasesOf(name),
  })),
];
const wanted = options.versions?.split(',');
const versions = allVersions.filter(({name}) => !wanted || wanted.includes(name));
const report = {};

// ---------- Addresses ----------

/** The page of the copy: README.md is the index of its folder. */
const targetOf = (page) => page.replace(/(^|\/)README\.md$/, '$1index.md');
const urlOf = (version, page) => `/en/${version.folder}/${targetOf(page).replace(/\.md$/, '/').replace(/(^|\/)index\/$/, '$1')}`;

// ---------- Headings ----------

/** The ids the docs have always had, by the rules of Python-Markdown. */
const publishedSlug = (text) =>
  text.normalize('NFKD').replace(/\P{ASCII}/gu, '').replace(/[^\w\s-]/g, '').trim().toLowerCase().replace(/[-\s]+/g, '-');

/** The ids Douze gives, by the rules of GitHub (Slugger.cs). */
const douzeSlug = (text) => text.toLowerCase().replace(/[^\p{L}\p{M}\p{N}\s_-]/gu, '').replace(/ /g, '-') || 'heading';

const ENTITIES = {'&amp;': '&', '&lt;': '<', '&gt;': '>', '&quot;': '"', '&#39;': "'"};

/** The text of a heading, without its Markdown. */
function plain(markdown) {
  return markdown
    .split(/(`+[^`]*`+)/)
    .map((part) =>
      part.startsWith('`')
        ? part.replace(/^`+|`+$/g, '')
        : part
            .replace(/!\[([^\]]*)\]\([^)]*\)/g, '$1')
            .replace(/\[([^\]]*)\]\([^)]*\)/g, '$1')
            .replace(/<\/?[a-z][^>]*>/gi, '')
            .replace(/\\([\\`*_{}[\]()#+.!<>|-])/g, '$1')
            .replace(/(\*\*|\*|~~)/g, '')
            .replace(/&\w+;|&#39;/g, (entity) => ENTITIES[entity] ?? entity),
    )
    .join('')
    .trim();
}

// The emoji the docs use by name. Markdig's `emojis` extension also makes emoji of `:)` and arrows of `->`.
const EMOJI = {':arrow_up:': '⬆️', ':thumbsup:': '👍', ':smile:': '😄', ':heart:': '❤️'};

// ---------- Pages ----------

const KINDS = [
  ['reference/modules/', 'module reference'],
  ['reference/', 'reference'],
  ['guides/', 'guide'],
  ['topics/', 'topic'],
  ['getting-started/', 'getting started'],
];
const BRACE = /(?<![{\\])\{(?=[A-Za-z][\w. -]*\})/g;
const NO_BACKLINK = /^user-manual\/(index|glossary|troubleshooting|getting-started\/(roles-and-permissions|training-paths|features))\.md$|\/index\.md$/;

const titleOf = (front, body, page) =>
  plain(front.match(/^title:\s*["']?(.+?)["']?\s*$/m)?.[1] ?? body.match(/^#\s+(.+?)\s*(\{#[^}]+\})?$/m)?.[1] ?? path.posix.basename(page, '.md'));

const listOf = (front, key) =>
  (front.match(new RegExp(`^${key}:\\s*\\n((?:\\s*-\\s.+(?:\\n|$))+)`, 'm'))?.[1] ?? '')
    .split('\n')
    .map((line) => line.replace(/^\s*-\s*["']?|["']?\s*$/g, ''))
    .filter(Boolean);

/** What the pages of a version need to know of each other. */
function readVersion(version) {
  const files = listFiles(version.source);
  const pages = files.filter((file) => file.endsWith('.md'));
  const titles = new Map();
  const backlinks = new Map();

  for (const page of pages) {
    const {front, body} = splitPage(fs.readFileSync(path.join(version.source, page), 'utf8'));
    titles.set(page, titleOf(front, body, page));

    if (page.startsWith('user-manual/') && !NO_BACKLINK.test(page) && !/^backlink:\s*false/m.test(front)) {
      for (const target of new Set(listOf(front, 'technical_manual'))) {
        backlinks.set(target, [...(backlinks.get(target) ?? []), page]);
      }
    }
  }

  return {files: new Set(files), pages, titles, backlinks};
}

function convert(version, info, page, text, authors) {
  const counts = (report[version.name] ??= {pages: 0, headingIds: 0, demotedTitles: 0, readmeLinks: 0, assetLinks: 0, asideTitles: 0, braces: 0});
  const {front, body} = splitPage(text);
  const folder = path.posix.dirname(page);
  const hasIds = /^(features|packages):/m.test(front);
  const published = new Set();
  const douze = new Map();
  let hasTitle = false;
  let fence = null;

  const link = (target) => {
    if (/^([a-z][a-z0-9+.-]*:|\/|#|\?)/i.test(target)) {
      return target;
    }

    const [, file, suffix] = target.match(/^([^?#]*)(.*)$/);
    const resolved = path.posix.join(folder, decodeURIComponent(file));

    if (!info.files.has(resolved)) {
      return target;
    }

    if (resolved.endsWith('.md')) {
      if (/README\.md$/.test(file)) {
        counts.readmeLinks++;
      }

      return file.replace(/README\.md$/, 'index.md') + suffix;
    }

    counts.assetLinks++;

    return encodeURI(`/en/${version.folder}/${resolved}`) + suffix;
  };

  // The All Contributors bot links a contribution without a page to an anchor that doesn't exist, and the portraits
  // repeat the names next to them. Same changes as ../docs-site/plugins/rehype-contributors.mjs.
  const source =
    page === 'community/contributors/README.md'
      ? body
          .replace(/<a href="#(?!contributors-")[^"]*" title="([^"]*)">(.*?)<\/a>/g, '<span title="$1" role="img" aria-label="$1">$2</span>')
          .replace(/(<a [^>]*)title="([^"]*)"/g, '$1title="$2" aria-label="$2"')
          .replace(/(<img src="(?![^"]*\/badge\/)[^>]*?)alt="[^"]*"/g, '$1alt=""')
      : body;

  const lines = source.split('\n').map((line) => {
    const marker = line.match(/^\s*(`{3,}|~{3,})/)?.[1];

    if (marker) {
      fence = fence === null ? marker : line.trim() === marker && marker.startsWith(fence) ? null : fence;
      return line;
    }

    if (fence !== null) {
      return line;
    }

    const heading = line.match(/^(#{1,6})\s+(.*?)\s*#*\s*$/);

    if (heading) {
      let [, level, content] = heading;
      const isTitle = level === '#' && !hasTitle;

      if (level === '#' && hasTitle) {
        level = '##';
        counts.demotedTitles++;
      }

      hasTitle ||= isTitle;

      if (/\{#[^}]+\}$/.test(content)) {
        return `${level} ${content}`;
      }

      if (isTitle && hasIds) {
        return `${level} ${content} {#oc-page-title}`;
      }

      const value = plain(content);
      let id = publishedSlug(value);

      while (!id || published.has(id)) {
        const numbered = id.match(/^(.*)_(\d+)$/);
        id = numbered ? `${numbered[1]}_${Number(numbered[2]) + 1}` : `${id}_1`;
      }

      published.add(id);

      const slug = douzeSlug(value);
      const seen = douze.get(slug) ?? 0;
      douze.set(slug, seen + 1);

      // Markdig takes a `{name}` at the end of a heading for attributes, unless the heading has some.
      if ((seen === 0 ? slug : `${slug}-${seen}`) !== id || /\{/.test(content)) {
        counts.headingIds++;
        content += ` {#${id}}`;
      }

      // Also inside of inline code, at the end of a heading.
      content = content
        .split(/(`[^`]+`)/)
        .map((part, index) => {
          if (index % 2 === 0 || part.search(BRACE) < 0) {
            return part.replace(BRACE, '&#123;');
          }

          return `<code>${part.slice(1, -1).replace(/[{<>&]/g, (character) => `&#${character.charCodeAt(0)};`)}</code>`;
        })
        .join('');

      return `${level} ${content}`;
    }

    if (/^\s*:{3,}(?!tab)\w+\[.*`/.test(line)) {
      counts.asideTitles++;
      line = line.replaceAll('`', '');
    }

    // Links outside of inline code.
    return line
      .split(/(`+[^`]+`+)/)
      .map((part, index) =>
        index % 2 === 1
          ? part
          : part
              // Markdig also takes `{name}` in a text for attributes, and leaves it out of the page.
              .replace(BRACE, () => {
                counts.braces++;

                return '\\{';
              })
              .replace(/:(arrow_up|thumbsup|smile|heart):/g, (name) => EMOJI[name])
              .replace(/(\]\(\s*<?)([^)\s>]+)/g, (_, start, target) => start + link(target))
              .replace(/^(\s*\[[^\]]+\]:\s*)(\S+)/, (_, start, target) => start + link(target))
              .replace(/(<(?:a|img|source|video)\b[^>]*?\s(?:href|src|poster)=")([^"]+)/g, (_, start, target) => {
                const value = link(target);

                return start + (value.endsWith('.md') && info.files.has(path.posix.join(folder, target)) ? urlOf(version, path.posix.join(folder, target)) : value);
              }),
      )
      .join('');
  });

  counts.pages++;

  const pageLink = (target) => ({title: info.titles.get(target), url: urlOf(version, target), kind: KINDS.find(([prefix]) => target.startsWith(prefix))?.[1]});
  const missing = listOf(front, 'technical_manual').filter((target) => !info.titles.has(target));

  if (missing.length > 0) {
    throw new Error(`${page}: "technical_manual" lists pages that don't exist: ${missing.join(', ')}.`);
  }

  const oc = {
    source: version === LATEST ? `src/docs/${page}` : `src/docs-site/versioned_docs/version-${version.name}/${page}`,
    title: info.titles.get(page),
    manual: page.startsWith('user-manual/') ? 'user' : 'technical',
    technical: [...new Set(listOf(front, 'technical_manual'))].map(pageLink),
    user: (info.backlinks.get(page) ?? []).map(pageLink).sort((a, b) => a.title.localeCompare(b.title)),
    ...(authors && {updated: authors.date, authors: authors.authors}),
  };

  return `---\n${front ? `${front}\n` : ''}manual: ${oc.manual}\noc: ${JSON.stringify(oc)}\n---\n\n${lines.join('\n').replace(/^\n+/, '')}`;
}

function write(file, content) {
  fs.mkdirSync(path.dirname(file), {recursive: true});

  // A file that is the same keeps its date, so that Douze has nothing to do for it.
  if (!fs.existsSync(file) || !fs.readFileSync(file).equals(Buffer.from(content))) {
    fs.writeFileSync(file, content);
  }
}

async function writeVersion(version) {
  const info = readVersion(version);
  const history = version === LATEST ? await readHistory(DOCS) : new Map();
  const target = path.join(CONTENT, 'en', version.folder);
  const written = new Set(['_version.yml']);

  for (const file of info.files) {
    if (file.endsWith('.md')) {
      const name = targetOf(file);
      written.add(name);
      write(path.join(target, name), convert(version, info, file, fs.readFileSync(path.join(version.source, file), 'utf8'), history.get(file)));
    } else if (ASSETS.test(file)) {
      written.add(file);
      const content = fs.readFileSync(path.join(version.source, file));
      // An HTML file to download is a page for Douze: this keeps it at its address, without the layout of the docs.
      const front = file.endsWith('.html') ? `---\npermalink: /en/${version.folder}/${file}\nlayout: ""\nsearch: false\n---\n` : '';
      write(path.join(target, file), front ? front + content : content);
    }
  }

  // Data of every page of the folder. The docs show Liquid and Razor code, so they are not templates.
  write(path.join(target, '_version.yml'), `version: ${JSON.stringify(version.name)}\nlayout: doc.html\nliquid: false\n`);

  for (const file of listFiles(target)) {
    if (!written.has(file)) {
      fs.rmSync(path.join(target, file));
    }
  }

  return info;
}

// ---------- Navigation, versions and redirects ----------

function navigation(version, info) {
  const sidebars = version === LATEST ? currentSidebars : readJson(path.join(SITE, 'versioned_sidebars', `version-${version.name}-sidebars.json`));
  const linkOf = (id) => {
    if (!info.titles.has(`${id}.md`)) {
      throw new Error(`The navigation of ${version.name} has a page that doesn't exist: ${id}.`);
    }

    return urlOf(version, `${id}.md`);
  };
  const itemOf = (item) => ({
    label: item.label,
    ...(item.className && {icon: item.className.replace(/.*oc-menu-icon--/, '')}),
    ...(item.type === 'doc' && {link: linkOf(item.id)}),
    ...(item.type === 'link' && {link: item.href, external: true}),
    ...(item.type === 'category' && {...(item.link && {link: linkOf(item.link.id)}), items: item.items.map(itemOf)}),
  });
  const flatten = (items) => items.flatMap(({label, link, items: children = [], external}) => [...(link && !external ? [{label, link}] : []), ...flatten(children)]);
  const user = (sidebars.userManual ?? []).map(itemOf);
  const technical = sidebars.technicalManual.map(itemOf);

  return {user, technical, pages: {user: flatten(user), technical: flatten(technical)}};
}

const redirects = [
  {from: '/', to: '/en/latest/'},
  {from: '/en/', to: '/en/latest/'},
];
const moved = readJson(path.join(SITE, 'redirects.json'));

if (fs.existsSync(path.join(CONTENT, 'en'))) {
  for (const folder of fs.readdirSync(path.join(CONTENT, 'en'))) {
    if (!versions.some((version) => version.folder === folder)) {
      fs.rmSync(path.join(CONTENT, 'en', folder), {recursive: true});
    }
  }
}

for (const file of fs.existsSync(path.join(DATA, 'nav')) ? fs.readdirSync(path.join(DATA, 'nav')) : []) {
  if (!versions.some(({name}) => `${name}.json` === file)) {
    fs.rmSync(path.join(DATA, 'nav', file));
  }
}

for (const version of versions) {
  const info = await writeVersion(version);
  write(path.join(DATA, 'nav', `${version.name}.json`), JSON.stringify(navigation(version, info)));

  const pages = info.pages.map((page) => ({from: urlOf(version, page), to: urlOf(version, page)}));
  const old = Object.entries(moved[version.redirects] ?? {}).map(([from, to]) => ({from: urlOf(version, from), to: urlOf(version, to)}));
  const root = `/en/${version.folder}/`;

  redirects.push(...old);

  for (const alias of version.aliases) {
    // The pages of an alias are redirects, but its images and downloads are linked from other sites, so they are copies.
    for (const file of listFiles(path.join(CONTENT, 'en', version.folder)).filter((name) => ASSETS.test(name) && !name.endsWith('_version.yml'))) {
      const source = path.join(CONTENT, 'en', version.folder, file);
      const copy = path.join(CONTENT, 'en', alias, file);
      fs.mkdirSync(path.dirname(copy), {recursive: true});

      if (file.endsWith('.html')) {
        fs.writeFileSync(copy, fs.readFileSync(source, 'utf8').replace(root, `/en/${alias}/`));
      } else {
        fs.copyFileSync(source, copy);
      }
    }

    redirects.push(...[...pages, ...old].map(({from, to}) => ({from: from.replace(root, `/en/${alias}/`), to})));
  }
}

write(
  path.join(DATA, 'versions.json'),
  JSON.stringify(versions.map(({name, label, folder, stable = false, old = false, redirects: key}) => ({
    name,
    label,
    stable,
    old,
    path: `/en/${folder}/`,
    moved: Object.fromEntries(Object.entries(moved[key] ?? {}).map(([from, to]) => [urlOf({folder}, from), urlOf({folder}, to)])),
  }))),
);
write(path.join(DATA, 'redirects.json'), JSON.stringify(redirects));
fs.cpSync(path.join(HERE, 'static'), CONTENT, {recursive: true});
write(
  path.join(CONTENT, 'llms.txt'),
  fs.readFileSync(path.join(DOCS, 'llms.txt'), 'utf8').replace(/\]\((?!https?:|#)/g, '](https://github.com/OrchardCMS/OrchardCore/blob/main/src/docs/'),
);
fs.writeFileSync(path.join(HERE, '_report.json'), JSON.stringify(report, null, 2));
console.log(JSON.stringify(report));

if (options.watch) {
  // One page at a time: titles and links between the manuals of other pages are only updated by a full run.
  const info = readVersion(LATEST);
  const history = await readHistory(DOCS);
  console.log('Watching src/docs.');
  fs.watch(DOCS, {recursive: true}, (_, name) => {
    const page = name?.replaceAll('\\', '/');

    if (page?.endsWith('.md') && fs.existsSync(path.join(DOCS, page))) {
      write(path.join(CONTENT, 'en/latest', targetOf(page)), convert(LATEST, info, page, fs.readFileSync(path.join(DOCS, page), 'utf8'), history.get(page)));
    }
  });
}
