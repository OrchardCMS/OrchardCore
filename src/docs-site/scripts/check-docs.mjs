/**
 * Checks what Docusaurus doesn't: `npm run check`, also run by every build. Broken links and anchors, and pages of the
 * navigation that don't exist, are reported by the build itself.
 */
import fs from 'node:fs';
import path from 'node:path';
import sidebars from '../sidebars.mjs';
import {DOCS_DIR, SITE_DIR, listPages} from '../plugins/docs-files.mjs';

// Pages that are left out of the navigation on purpose.
const NOT_IN_NAVIGATION = [/^README$/, /^samples\//, /^development\//, /^releases\/4\.0\.0$/];

const errors = [];
const inNavigation = new Set();

(function collect(items) {
  for (const item of items) {
    if (item.type === 'doc') {
      inNavigation.add(item.id);
    } else if (item.type === 'category') {
      collect([...(item.link ? [item.link] : []), ...item.items]);
    }
  }
})(Object.values(sidebars).flat());

const pages = listPages(DOCS_DIR);

for (const page of pages) {
  const id = page.replace(/\.mdx?$/, '');

  if (!inNavigation.has(id) && !NOT_IN_NAVIGATION.some((pattern) => pattern.test(id))) {
    errors.push(`${page} is not in the navigation: add it to src/docs-site/sidebars.mjs.`);
  }

  // The syntax of MkDocs, which built these docs before, for pages written before the change.
  let fence = null;

  fs.readFileSync(path.join(DOCS_DIR, page), 'utf8')
    .split(/\r?\n/)
    .forEach((line, index) => {
      if (fence === null) {
        const place = `${page}:${index + 1}`;

        if (/^#\s.*\bOrchardCore\.[A-Z]/.test(line)) {
          errors.push(`${place} has a technical name in its title: list it under "features" or "packages" in the front matter.`);
        }

        if (/!\[(|image|img|alt text)\]\(/i.test(line.replace(/`[^`]*`/g, ''))) {
          errors.push(`${place} has an image without a description: say what it shows, as in ![The Features page](...).`);
        }

        for (const [frame] of line.matchAll(/<iframe[^>]*>/g)) {
          if (!/\stitle="(?!YouTube video player")[^"]+"/.test(frame)) {
            errors.push(`${place} has a video without its title: add title="..." to its embed code.`);
          }
        }
      }

      const marker = line.match(/^\s*(`{3,}|~{3,})/)?.[1];

      if (marker) {
        fence = fence === null ? marker : line.trim() === marker && marker.startsWith(fence) ? null : fence;
      } else if (fence === null && /^\s*(!!!\s*\w|\?\?\?\+?\s+\w|===!?\s+"|<\w+[^>]*\smarkdown[\s=>])/.test(line)) {
        errors.push(`${page}:${index + 1} uses MkDocs syntax. Write ":::note" for notes, "::::tabs" for tabs and <div class="oc-cards"> for cards, see src/docs/contributing/contributing-documentation.md.`);
      }
    });
}

const redirects = JSON.parse(fs.readFileSync(path.join(SITE_DIR, 'redirects.json'), 'utf8'));

for (const [version, moved] of Object.entries(redirects)) {
  const known = new Set(version === 'current' ? pages : listPages(path.join(SITE_DIR, 'versioned_docs', `version-${version}`)));

  for (const [from, to] of Object.entries(moved)) {
    if (!known.has(to)) {
      errors.push(`redirects.json sends ${from} of ${version} to ${to}, which doesn't exist.`);
    }

    if (known.has(from)) {
      errors.push(`redirects.json has a redirect for ${from} of ${version}, which still exists.`);
    }
  }
}

if (errors.length > 0) {
  console.error(errors.join('\n'));
  process.exit(1);
}

console.log(`Checked ${pages.length} pages.`);
