# Docs structure reference

## Toolchain

- **Douze**, in `src/docs-site`. The pages are outside of it, in `src/docs`.
- `douze.yml`: the steps of the build.
- `_data/sidebars/`: the navigation, with a file per manual and version. `_data/versions.yml`: the versions and their addresses. `_data/redirects.yml`: the old addresses that no page can list. `_data/theme.yml`: the settings of the theme.
- `_includes/`, `static/assets/`: what differs from the docs theme of Douze. `_includes/doc.html` adds the feature IDs, the links between the manuals and the authors.
- `versioned_docs/`: the docs of released versions. `stable` is the current release.
- `src/docs/**/_folder.yml`: the front matter shared by the pages of a folder, such as their menu.

Commands, in `src/docs-site`, with the .NET SDK of `global.json`:

```bash
dotnet tool restore                      # once, installs Douze
dotnet douze serve -s .. -w douze.yml    # preview on http://localhost:8080/en/latest/, updated as you save
dotnet douze -s .. -w douze.yml          # static site in _site, as the pull request check does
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

The files of `src/docs-site/_data/sidebars` are explicit trees:

```yaml
- label: Getting started
  link: /en/latest/user-manual/getting-started/ # its landing page, optional
  icon: rocket
  items:
    - { label: Title, link: /en/latest/reference/modules/Title/ }
    - { label: Commerce, link: "https://commerce.orchardcore.net/en/latest" } # another site
```

Only the top-level entries have an `icon`. The name is a [Lucide](https://lucide.dev) icon in `src/docs-site/static/assets/icons`; to add one, copy its SVG there and add its `.oc-menu-icon--<name>` rule to `static/assets/site.css`.

The build fails for a page that isn't in them, unless its front matter has `unlisted: true`.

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
3. Item under the appropriate category in `src/docs-site/_data/sidebars/latest-technical.yml`.
4. Content part? also link from `reference/modules/ContentParts/README.md`.

No manifest auto-linking — all references are manual.

## Redirects

When moving/renaming a page, preserve inbound links with its old address in its front matter. `aliases` starts from the folder that holds the page, `moved_from` from the root of the docs:

```yaml
---
aliases: ../old-folder/old-name/
moved_from: /old-folder/old-name/
---
```

`src/docs-site/_data/redirects.yml` is for the pages that were removed.

## Contributing notes

`src/docs/contributing/contributing-documentation.md`:
- Clone `main`, edit `src/docs/`, open the `OrchardCore.Docs` project in `OrchardCore.sln` for IDE support.
- Use `youtube-nocookie.com` for video embeds.
- PR process matches code contributions.
