import {toString} from 'mdast-util-to-string';
import {visit} from 'unist-util-visit';

/**
 * Gives headings the ids the docs have always had, so links to a heading from other sites, issues and older docs keep
 * working. They follow Python-Markdown's rules, which differ from Docusaurus' own for punctuation ("A & B" is `a-b`, not
 * `a--b`), accents, and repeated headings (`setup_1`, not `setup-1`).
 *
 * A heading with an explicit id, such as `## Setup {#my-id}`, keeps it.
 *
 * A page has one title, so every other `#` heading becomes a `##` one: Docusaurus gives no id to a title, and leaves it
 * out of the table of contents.
 *
 * The title of a page with feature ids had them in its own id, so a section with the same name as the page, such as Liquid,
 * keeps the plain one. The title takes an id that no section has, which isn't rendered.
 */
export function slugify(text) {
  return text
    .normalize('NFKD')
    .replace(/[^\x00-\x7F]/g, '')
    .replace(/[^\w\s-]/g, '')
    .trim()
    .toLowerCase()
    .replace(/[-\s]+/g, '-');
}

export default function remarkHeadingIds() {
  return (tree, file) => {
    const {features, packages} = file.data.frontMatter ?? {};
    const used = new Set();
    let hasTitle = false;

    visit(tree, 'heading', (heading) => {
      if (heading.depth === 1) {
        const isTitle = !hasTitle;
        heading.depth = isTitle ? 1 : 2;
        hasTitle = true;

        if (isTitle && (features || packages)) {
          heading.data = {...heading.data, hProperties: {...heading.data?.hProperties, id: 'oc-page-title'}};
          return;
        }
      }

      const text = toString(heading, {includeHtml: false});

      if (/\{#[^}]+\}\s*$/.test(text) || heading.data?.hProperties?.id) {
        return;
      }

      let id = slugify(text);

      while (!id || used.has(id)) {
        const numbered = id.match(/^(.*)_(\d+)$/);
        id = numbered ? `${numbered[1]}_${Number(numbered[2]) + 1}` : `${id}_1`;
      }

      used.add(id);
      heading.data = {...heading.data, hProperties: {...heading.data?.hProperties, id}};
    });
  };
}
