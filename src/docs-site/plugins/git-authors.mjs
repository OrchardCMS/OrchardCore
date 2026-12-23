import {execFile} from 'node:child_process';
import {promisify} from 'node:util';
import {DOCS_DIR} from './docs-files.mjs';

const BOTS = /\[bot\]|^renovate|^dependabot|^copilot$/i;

const histories = new Map();

/**
 * The people who wrote each page of a docs folder, those with the most commits first, and the date of its last commit,
 * from one read of the Git history. Pages of older versions have both in their front matter, added by
 * scripts/new-version.mjs, since the history of the copied file is only the copy.
 */
export function readHistory(docs = DOCS_DIR) {
  if (!histories.has(docs)) {
    histories.set(
      docs,
      load(docs).catch((error) => {
        console.warn(`The authors of the pages are left out, because the Git history can't be read: ${error.message}`);

        return new Map();
      }),
    );
  }

  return histories.get(docs);
}

async function load(docs) {
  const {stdout} = await promisify(execFile)(
    'git',
    ['log', '--no-merges', '--relative', '--format=@%as|%aN', '--name-only', '--', '*.md', '*.mdx'],
    {cwd: docs, maxBuffer: 256 * 1024 * 1024},
  );
  const pages = new Map();
  let commit;

  for (const line of stdout.split('\n')) {
    if (line.startsWith('@')) {
      const separator = line.indexOf('|');
      commit = {date: line.slice(1, separator), author: line.slice(separator + 1)};
    } else if (line) {
      const page = pages.get(line) ?? {date: commit.date, commits: new Map()};
      pages.set(line, page);

      if (!BOTS.test(commit.author)) {
        page.commits.set(commit.author, (page.commits.get(commit.author) ?? 0) + 1);
      }
    }
  }

  return new Map(
    [...pages].map(([page, {date, commits}]) => [page, {date, authors: [...commits].sort((a, b) => b[1] - a[1]).map(([name]) => name)}]),
  );
}
