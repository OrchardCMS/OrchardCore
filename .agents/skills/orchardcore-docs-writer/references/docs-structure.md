# Docs structure reference

## Toolchain

- **Douze**, in `src/docs-site`. The pages are outside of it, in `src/docs`.
- `douze.yml`: the steps of the build. `versions.config.mjs`: the versions and their addresses. `redirects.json`: the pages that moved.
- `sidebars.mjs`: the navigation, with one list per manual.
- `scripts/prepare.mjs`: copies the pages of every version to `_content`, with the heading ids, links between the manuals, authors and dates.
- `_includes/`, `static/assets/`: the theme.
- `versioned_docs/`, `versioned_sidebars/`, `versions.json`: the docs of released versions.

Commands, in `src/docs-site` (Node.js 22+ and the .NET SDK of `global.json`):

```bash
npm start               # local preview of the current docs
npm run build           # static output in _site/, with every version
npm run build:latest    # the same, with the current docs only
npm run serve           # shows the versions that were built last
npm run check           # navigation, redirects and leftover MkDocs syntax
```

## Directory map (`src/docs/`)

| Folder | Contents |
|--------|----------|
| `README.md` | home / "About Orchard Core" |
| `community/` | contributors, owners |
| `contributing/` | contributing-code.md, contributing-documentation.md, code review, issues |
| `getting-started/` | install, CMS setup, theme, dev tools |
| `guides/` | 20+ tutorials, each `guides/<name>/README.md` |
| `reference/` | API + module reference |
| `reference/modules/<Name>/README.md` | one folder per module (~100), no `OrchardCore.` prefix |
| `reference/glossary/`, `branding/`, `libraries/` | supporting reference |
| `releases/` | per-version release notes |
| `topics/` | deep-dive topics (content management, security, workflows, …) |

## Navigation

`src/docs-site/sidebars.mjs` is an explicit tree, built with three helpers:

```js
page('Title', 'reference/modules/Title/README'),            // a page, by its path without the extension
link('Commerce', 'https://commerce.orchardcore.net/en/latest'), // another site
section('Getting started', 'user-manual/getting-started/index', [ /* items */ ]), // the landing page is optional
```

Top-level entries only are wrapped in `icon('rocket', section(...))`. The name is a [Lucide](https://lucide.dev) icon in `src/docs-site/static/assets/icons`; to add one, copy its SVG there and add its `.icon--<name>` and `.oc-menu-icon--<name>` rules to `static/assets/site.css`.

`npm run check`, which every build runs, reports the pages that aren't in it.

## Module header convention

```markdown
---
features:
  OrchardCore.<Id>: <Feature name in Manifest.cs>
---

# <Display Name>
```

The site shows the IDs under the title. List every feature of the module, with the ID and name in its `Manifest.cs`. A page about a library lists its NuGet packages under `packages` instead. IDs are never part of a title or a heading.

## Adding a new module's docs

1. `src/docs/reference/modules/<Name>/README.md` — header + features, configuration, recipe steps, placement, migrations, demo videos as relevant.
2. Link from `reference/modules/README.md`.
3. `page(...)` entry under the appropriate category in `src/docs-site/sidebars.mjs`.
4. Content part? also link from `reference/modules/ContentParts/README.md`.

No manifest auto-linking — all references are manual.

## Redirects

When moving/renaming a page, preserve inbound links in `src/docs-site/redirects.json`, under `current`:

```json
"old/path/README.md": "new/path/README.md"
```

## Contributing notes

`src/docs/contributing/contributing-documentation.md`:
- Clone `main`, edit `src/docs/`, open the `OrchardCore.Docs` project in `OrchardCore.sln` for IDE support.
- Use `youtube-nocookie.com` for video embeds.
- PR process matches code contributions.
