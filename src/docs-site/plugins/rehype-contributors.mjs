import {visit} from 'unist-util-visit';

/**
 * The All Contributors bot links a contribution that has no page of its own to an anchor that doesn't exist, such as
 * `#content-sebastienros`. Its emoji are kept, without the dead links.
 */
export default function rehypeContributors() {
  return (tree, file) => {
    if (!file.path?.replaceAll('\\', '/').endsWith('/community/contributors/README.md')) {
      return;
    }

    visit(tree, 'element', (node) => {
      const href = node.properties?.href;

      if (node.tagName === 'a' && typeof href === 'string' && href.startsWith('#') && href !== '#contributors-') {
        node.tagName = 'span';
        node.properties = {title: node.properties.title};
      }
    });
  };
}
