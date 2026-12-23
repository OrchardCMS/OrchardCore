import {toString} from 'mdast-util-to-string';
import {visit} from 'unist-util-visit';

/**
 * Tabs in plain Markdown pages, written like admonitions:
 *
 *     ::::tabs
 *
 *     :::tab[Liquid]
 *     ...
 *     :::
 *
 *     :::tab[Razor]
 *     ...
 *     :::
 *
 *     ::::
 *
 * Docusaurus' own <Tabs> need MDX, where every `{` and `<` in the text has to be escaped, and these docs are full of
 * Liquid (`{{ }}`) and Razor (`List<T>`). The directives are rendered with the same component, see
 * src/theme/MDXComponents.js.
 *
 * Choosing a tab chooses it in every group with the same tabs, on every page.
 */
export default function remarkTabs() {
  return (tree, file) => {
    visit(tree, 'containerDirective', (node) => {
      if (node.name !== 'tabs') {
        return;
      }

      const labels = [];

      for (const tab of node.children) {
        if (tab.type !== 'containerDirective' || tab.name !== 'tab') {
          file.fail('A ":::tabs" block can only contain ":::tab[Label]" blocks. Check that it opens with more colons than its tabs.', tab);
        }

        const [first, ...rest] = tab.children;
        const label = first?.data?.directiveLabel ? toString(first) : '';

        if (!label) {
          file.fail('A tab needs a label, such as ":::tab[Liquid]".', tab);
        }

        labels.push(label);
        tab.type = 'tab';
        tab.children = rest;
        tab.data = {hName: 'tabitem', hProperties: {value: label, label}};
      }

      node.type = 'tabs';
      node.data = {hName: 'tabs', hProperties: {'data-group': groupOf(labels)}};
    });
  };
}

function groupOf(labels) {
  // Liquid and Razor are the choice readers make most: it follows them even where a third tab is offered.
  if (labels.includes('Liquid')) {
    return 'template-language';
  }

  return labels
    .map((label) => label.toLowerCase().replace(/[^a-z0-9]+/g, '-'))
    .sort()
    .join('_');
}
