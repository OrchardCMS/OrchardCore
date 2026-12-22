import {toString} from 'mdast-util-to-string';
import {visit} from 'unist-util-visit';

/**
 * Gives assistive technologies what Markdown has no syntax for:
 *
 * - a table with an empty header row, such as the Menu / Permission / Feature table of the User Manual, has its headers
 *   in the first column instead;
 * - the checkboxes of a task list say whether the task is done.
 */
export default function rehypeAccessibility() {
  return (tree) => {
    visit(tree, 'element', (node) => {
      if (node.tagName === 'table') {
        useRowHeaders(node);
      } else if (node.tagName === 'input' && node.properties?.type === 'checkbox') {
        node.properties.ariaLabel ??= node.properties.checked ? 'Done' : 'Not done';
      }
    });
  };
}

const elements = (node, ...names) => node.children.filter((child) => child.type === 'element' && names.includes(child.tagName));

function useRowHeaders(table) {
  const [head] = elements(table, 'thead');

  if (!head || toString(head).trim() !== '' || JSON.stringify(head).includes('"img"')) {
    return;
  }

  table.children = table.children.filter((child) => child !== head);
  table.properties = {...table.properties, className: [...(table.properties?.className ?? []), 'oc-facts']};

  for (const body of elements(table, 'tbody')) {
    for (const row of elements(body, 'tr')) {
      const [first] = elements(row, 'td');

      if (first) {
        first.tagName = 'th';
        first.properties = {...first.properties, scope: 'row'};
      }
    }
  }
}
