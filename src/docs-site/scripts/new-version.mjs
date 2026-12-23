/**
 * Publishes the current docs as a version: `npm run new-version -- 4.0`.
 *
 * It copies src/docs to versioned_docs/version-4.0 and sidebars.mjs to versioned_sidebars, with the authors and the date
 * of each page, and adds the version to versions.json. The first version there is served at /en/stable/, and the one that
 * was first moves to its own number. Run it again to update a version.
 *
 * `--from <folder>` takes the docs from another checkout of the repository, such as the tag of a release. The workflow
 * .github/workflows/create_docs_version_pr.yml runs it that way for every release.
 */
import fs from 'node:fs';
import path from 'node:path';
import {pathToFileURL} from 'node:url';
import {parseArgs} from 'node:util';
import {SITE_DIR, listPages, splitPage} from './docs-files.mjs';
import {readHistory} from './git-authors.mjs';

const {values: options, positionals} = parseArgs({options: {from: {type: 'string'}}, allowPositionals: true});
const [version] = positionals;

if (!/^\d+\.\d+$/.test(version ?? '')) {
  console.error('Give the version as major.minor: npm run new-version -- 4.0');
  process.exit(1);
}

const source = options.from ? path.resolve(options.from) : path.resolve(SITE_DIR, '../..');
const sourceDocs = path.join(source, 'src/docs');
const sourceSite = path.join(source, 'src/docs-site');

if (!fs.existsSync(path.join(sourceSite, 'sidebars.mjs'))) {
  console.error(`${source} has no src/docs-site: its docs were written for MkDocs, and can't be published by this script.`);
  process.exit(1);
}

const LEFT_OUT = new Set(['.vscode', 'bin', 'obj', 'node_modules', 'llms.txt', 'OrchardCore.Docs.csproj']);
const target = path.join(SITE_DIR, 'versioned_docs', `version-${version}`);
const history = await readHistory(sourceDocs);
const {default: sidebars} = await import(pathToFileURL(path.join(sourceSite, 'sidebars.mjs')));

fs.rmSync(target, {recursive: true, force: true});
fs.cpSync(sourceDocs, target, {
  recursive: true,
  filter: (file) => !LEFT_OUT.has(path.basename(file)),
});

// By the files, since the history also has pages that were removed, or had other casing in their name.
for (const page of listPages(target)) {
  const file = path.join(target, page);
  const {date, authors} = history.get(page) ?? {};

  if (!date) {
    continue;
  }

  const {front, body} = splitPage(fs.readFileSync(file, 'utf8'));
  const names = authors.length > 0 ? `page_authors:\n${authors.map((name) => `  - ${JSON.stringify(name)}\n`).join('')}` : '';
  const details = `last_update:\n  date: ${date}\n${names}`;
  fs.writeFileSync(file, `---\n${front ? `${front}\n` : ''}${details}---\n\n${body.replace(/^\n+/, '')}`);
}

const writeJson = (file, value) => fs.writeFileSync(path.join(SITE_DIR, file), `${JSON.stringify(value, null, 2)}\n`);
const readJson = (folder, file) => JSON.parse(fs.readFileSync(path.join(folder, file), 'utf8'));

writeJson(`versioned_sidebars/version-${version}-sidebars.json`, sidebars);
writeJson(
  'versions.json',
  [...new Set([version, ...readJson(SITE_DIR, 'versions.json')])].sort((a, b) => b.localeCompare(a, 'en', {numeric: true})),
);
writeJson('redirects.json', {...readJson(SITE_DIR, 'redirects.json'), [version]: readJson(sourceSite, 'redirects.json').current});

console.log(`Version ${version} is in ${path.relative(process.cwd(), target)}. Build the site to check it.`);
