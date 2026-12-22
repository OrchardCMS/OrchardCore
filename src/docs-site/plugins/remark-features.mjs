/**
 * Shows the ids of the features a page is about under its title. They are technical names, for recipes, code and
 * configuration, so they are kept out of the title. A page lists them in its front matter, with their names as the
 * manifest of the module gives them:
 *
 *     features:
 *       OrchardCore.Templates: Templates
 *       OrchardCore.AdminTemplates: Admin Templates
 *
 * A page about a library, which isn't a feature, lists its NuGet packages instead:
 *
 *     packages:
 *       - OrchardCore.Data
 */
const element = (hName, className, children) => ({type: 'ocElement', data: {hName, hProperties: className ? {className: [className]} : {}}, children});
const text = (value) => ({type: 'text', value});
const code = (value) => ({type: 'inlineCode', value});

const line = (label, values) =>
  element('p', 'oc-ids', [element('span', 'oc-ids__label', [text(label)]), ...values.flatMap((value) => [text(' '), code(value)])]);

const rows = (features) =>
  element(
    'dl',
    'oc-ids__list',
    features.map(([id, name]) => element('div', null, [element('dt', null, [text(name)]), element('dd', null, [code(id)])])),
  );

// A module with many features shows the first ones, so its page still starts with its text.
const MAXIMUM = 8;
const SHOWN = 4;

function list(features) {
  const shown = features.length > MAXIMUM ? SHOWN : features.length;
  const rest = features.slice(shown);

  return element('div', 'oc-ids', [
    element('p', 'oc-ids__label', [text('Feature IDs')]),
    rows(features.slice(0, shown)),
    ...(rest.length > 0 ? [element('details', null, [element('summary', null, [text(`${rest.length} more feature IDs`)]), rows(rest)])] : []),
  ]);
}

export default function remarkFeatures() {
  return (tree, file) => {
    const {features, packages = []} = file.data.frontMatter ?? {};
    const entries = Object.entries(features ?? {});
    const nodes = [];

    if (entries.length === 1) {
      nodes.push(line('Feature ID', [entries[0][0]]));
    } else if (entries.length > 1) {
      nodes.push(list(entries));
    }

    if (packages.length > 0) {
      nodes.push(line(packages.length === 1 ? 'NuGet package' : 'NuGet packages', packages));
    }

    const heading = tree.children.findIndex((child) => child.type === 'heading' && child.depth === 1);
    tree.children.splice(heading + 1, 0, ...nodes);
  };
}
