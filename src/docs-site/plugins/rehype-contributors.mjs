import {visit} from 'unist-util-visit';

/**
 * The All Contributors bot links a contribution that has no page of its own to an anchor that doesn't exist, such as
 * `#content-sebastienros`. Its emoji are kept, without the dead links.
 *
 * Its emoji are named after their contribution, and the portraits, next to the names they repeat, are decorative.
 */
export default function rehypeContributors() {
  return (tree, file) => {
    if (!file.path?.replaceAll('\\', '/').endsWith('/community/contributors/README.md')) {
      return;
    }

    visit(tree, 'element', (node) => {
      const href = node.properties?.href;

      if (node.tagName === 'img' && !node.properties.src?.includes('/badge/')) {
        node.properties.alt = '';

        return;
      }

      if (node.tagName === 'a' && node.properties.title) {
        node.properties.ariaLabel = node.properties.title;
      }

      if (node.tagName === 'a' && typeof href === 'string' && href.startsWith('#') && href !== '#contributors-') {
        node.tagName = 'span';
        node.properties = {title: node.properties.title, role: 'img', ariaLabel: node.properties.title};
      }
    });
  };
}
