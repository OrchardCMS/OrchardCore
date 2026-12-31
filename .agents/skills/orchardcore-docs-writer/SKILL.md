---
name: orchardcore-docs-writer
description: Authors OrchardCore documentation — User Manual pages for people who use the admin, Technical Manual pages and module README docs for developers, nav entries, admonitions, tabbed content, and redirects. Use when the user needs to add or edit a docs page, document a new module or feature, keep the docs in sync with a code change, build/serve the docs site, or wire a page into the navigation.
---

# OrchardCore Docs Writer

This skill guides you through writing OrchardCore documentation following project conventions.

The docs site is built with **Douze**. The pages live under `src/docs/`; the site (configuration, navigation, theme) is in `src/docs-site/`. The navigation is **explicit** in `src/docs-site/_data/sidebars`, with a file per manual: the build fails for a page that isn't there.

## Two manuals

The site has two manuals. A code change often needs both; update them in the same pull request as the code.

| | User Manual | Technical Manual |
|---|---|---|
| Folder | `src/docs/user-manual/` | everything else under `src/docs/` |
| Reader | Editors, site builders, administrators working in the admin | Developers and IT teams |
| Content | Tasks: menu path, numbered steps with the exact on-screen labels, fields, permission, feature | Modules, configuration, recipes, APIs, extension points, code |
| Never | Code, JSON, `appsettings.json`, recipes | Admin click-by-click steps (link the User Manual instead) |

**Be honest**: take menu paths from `AdminMenu.cs`, labels from the Razor views (`T["..."]`, exact case), permission descriptions from the permission provider, feature names and ids from `Manifest.cs`, and check behavior in drivers, controllers and settings, or on a running site. Never write from memory or from older docs.
**Menu paths**: write them as one bold run with → between the labels, like **Tools → Features**. Never `>`, `->`, italics or code formatting.


**User Manual page template** (see `src/docs/contributing/contributing-documentation.md`):

```markdown
---
title: Users
description: Add people to the site, reset their passwords, and give them roles.
technical_manual:
  - reference/modules/Users/README.md
---

# Users

Short introduction.

| | |
| --- | --- |
| **Menu** | **Access control > Users** |
| **Permission** | *Manage security settings and all users* |
| **Feature** | **Users** (`OrchardCore.Users`) |

## Add a user

1. Open **Access control > Users** and click **Add user**.
2. Type the **User name** and the **Email**.
3. Click **Save**.
```

- Quote labels exactly as they appear on screen (everything is in sentence case, except the names of workflow activities and events, see `src/docs/contributing/writing-ui-text.md`).
- Sentence-case task headings; one action per step; **Click** buttons, **Choose** from lists, **Tick**/**Clear** checkboxes, **Type** text.
- `technical_manual` paths are relative to `src/docs/`. The layout `src/docs-site/_includes/doc.html` turns them into the boxes linking the two manuals; never write those boxes by hand.
- Add the page to `src/docs-site/_data/sidebars/latest-user.yml`, under the job it belongs to, with the page title as label. A new feature also needs its row in `user-manual/getting-started/features.md`.
- When a label, menu path or feature is renamed or removed, search `src/docs/user-manual/` for the old text and fix every page.

## Where pages live

| Section | Path under `src/docs/` |
|---------|------------------------|
| Home | `README.md` |
| User Manual | `user-manual/<section>/<page>.md` |
| Technical Manual landing | `technical-manual/index.md` |
| Getting started | `getting-started/` |
| Guides (tutorials) | `guides/<name>/README.md` |
| Key topics | `topics/<topic>/README.md` |
| Module reference | `reference/modules/<Name>/README.md` |
| Releases | `releases/` |
| Contributing | `contributing/` |

Module name in the path drops the `OrchardCore.` prefix: `OrchardCore.Title` → `reference/modules/Title/README.md`.

## Workflow A: add a page to an existing area

### Step 1: Write the Markdown

Create the file under the right section. For a module, use the header convention:

```markdown
---
features:
  OrchardCore.Title: Title
---

# Title

Short description of what the module does.

## Section
...
```

### Step 2: Add it to the navigation

Edit `src/docs-site/_data/sidebars/latest-technical.yml` (or `latest-user.yml`), under the matching section. An item has a label and the address of its page:

```yaml
- label: Core modules
  items:
    - { label: Display management, link: /en/latest/reference/modules/DisplayManagement/ }
    - { label: My module, link: /en/latest/reference/modules/MyModule/ } # added
```

### Step 3: Build / preview

In `src/docs-site`, with the .NET SDK of `global.json`:

```bash
dotnet tool restore                      # once, installs Douze
dotnet douze serve -s .. -w douze.yml    # preview on http://localhost:8080/en/latest/, updated as you save
dotnet douze -s .. -w douze.yml          # static site in _site, as the pull request check does
```

## Workflow B: document a new module

1. Create `src/docs/reference/modules/<Name>/README.md` (no `OrchardCore.` prefix) titled with the name of the module, and list its features (ID and name, from `Manifest.cs`) under `features` in the front matter. Never put a feature or module ID in a title or a heading.
2. Link it from `src/docs/reference/modules/README.md` (the module index).
3. Add an item in `src/docs-site/_data/sidebars/latest-technical.yml` under the right category (CMS Modules / Core Modules / Content Parts / …).
4. If it's a content part, also link from `reference/modules/ContentParts/README.md`.

Module docs are **not** auto-discovered from the manifest — every link is manual.

## Markdown conventions

Pages are plain Markdown (CommonMark), so `{{ }}` and `List<T>` need no escaping.

### Notes

```markdown
:::note

A neutral aside.

:::

:::warning[A title of its own]

Something that can bite.

:::
```

Types: `note`, `tip`, `info`, `warning`, `danger`.

### Samples in several languages

A code group shows each sample in a tab named by its `title`. Use the labels `Liquid` and `Razor`, in this order: a choice applies to every group with the same labels.

````markdown
:::code-group

```liquid title="Liquid"
{{ Model.ContentItem | display_text }}
```

```razor title="Razor"
@Model.ContentItem.DisplayText
```

:::
````

Use `::::tabs` with `:::tab[Label]` blocks only when a tab holds more than one sample.

### Code of the repository

Import a sample that is code of the repository instead of copying it, on a line of its own. `@/` is the root of the repository, `[Razor]` the title or the label of the tab, and `#name` a region between `// begin-snippet: name` and `// end-snippet` comments:

```markdown
<<< @/src/OrchardCore.Modules/OrchardCore.Taxonomies/Views/TermItem.cshtml[Razor]
<<< @/test/OrchardCore.Tests.Modules/WorkflowsSample/UpperCaseExpressionProvider.cs#expression-provider
```

Import files of `src/OrchardCore*` and `test/OrchardCore.Tests.Modules` only, as a change to these folders builds the docs again, and add regions only to the sample modules of `test/OrchardCore.Tests.Modules`. Read the file first, and make the text around the import match what it does.

### Code fences

Always tag the language: ` ```csharp `, ` ```json `, ` ```bash `, ` ```liquid `. `title="Startup.cs"` shows a file name and `{2,4-6}` highlights lines. The build checks the JSON, XML, YAML and command line samples: use `jsonc` for JSON with comments, and ` ```json nocheck ` for an excerpt that isn't complete, such as one with `...`.

### YouTube embeds

Host videos on YouTube, and never commit a video or its assets to the repository. Use privacy mode — `https://www.youtube-nocookie.com/embed/<id>`.

## Screenshots

Screenshots follow the specification in `AGENTS.md` (Screenshots) and `src/docs/contributing/contributing-documentation.md`: 1280x800 window at scale 1, light mode with the Gray admin scheme, Blog recipe site with sample data (a guide that sets up its own site in a tenant or on a second site with `--site`), titles in the top bar and the Menu actions layout, WebP quality 82 under 150 KB, in the `images` folder next to the page, right after the paragraph that introduces the screen. Add each screen to `shots` in `.scripts/docs/screenshots.cs` and run the script with `dotnet run .scripts/docs/screenshots.cs -- --url <site address> --password <admin password>`, which only needs the .NET SDK; never take or edit a screenshot by hand.

## Docs theme

The site uses the docs theme of Douze. What differs from it is in `src/docs-site/_includes/` (`doc.html`, the `version-*.liquid` files that hide the menu and the banner of the versions while the site has a single one, and a file in `theme/` for each part of the theme it replaces) and `src/docs-site/static/assets/` (`site.css`, `search.js`, icons and fonts); `dotnet douze theme` lists the files of the theme. Prefer a variable or a small part of the theme over a copy of a whole layout. `site.css` holds the tokens: every color and radius is a custom property defined at its top for the light and dark modes, and the rules use the tokens.

When you change the theme, or the HTML of a page such as the cards on the home page, avoid the habits that make a design look generated:

1. No thick colored left (or top) border on cards, callouts or tables for emphasis: use a plain border, a light tint or a stronger heading.
2. No dotted or dashed dividers or borders added for decoration.
3. No gradient text, and no purple-to-blue gradient.
4. No sparkles as shorthand for AI.
5. No emoji in the theme, headings or buttons.
6. No badges or pills unless they carry a status the reader acts on.
7. No row of stat cards at the top of a page.
8. No cards inside cards, and don't wrap every section in a card.
9. No icon in front of every heading or list item. In the menu, only the top-level entries have one.
10. No glassmorphism, heavy blur, glow or colored shadows.
11. No labels, captions or helper text that restate the obvious.
12. No grid of identical cards for content that isn't a collection.
13. Sentence case headings, and no ALL-CAPS eyebrow or label above a section.
14. No hover effect that moves the layout (scale or shift).
15. Colors, type and radii come from the tokens in `site.css`, never one-off values or inline styles.
16. No fake live indicators, such as pulsing dots, for things that aren't real-time.

Check the result at phone and desktop widths, in light and dark mode.

## Moving / renaming a page

List its old address in its front matter, so old links still find it. `aliases` starts from the folder that holds the page, `moved_from` from the root of the docs:

```yaml
---
aliases: ../old-folder/old-name/
moved_from: /old-folder/old-name/
---
```

## Publishing

The site shows the docs of `main`, at `/en/latest/`. The `publish_docs.yml` workflow builds it and publishes it to GitHub Pages for every change of `src/docs` or `src/docs-site` in `main`.

## Quick Reference

### Toolchain

| Item | Value |
|------|-------|
| Generator | Douze |
| Site | `src/docs-site` |
| Config | `src/docs-site/douze.yml` |
| Navigation | `src/docs-site/_data/sidebars` |
| Pages | `src/docs` |
| Serve | `dotnet douze serve -s .. -w douze.yml` |
| Build | `dotnet douze -s .. -w douze.yml` |

### Module header

```markdown
---
features:
  OrchardCore.<Id>: <Feature name in Manifest.cs>
---

# <Display Name>
```

## Gotchas

- A new page must be added to a file of `src/docs-site/_data/sidebars`, or the build fails. A page that must stay out of it has `unlisted: true` in its front matter.
- A block that holds other blocks (tabs, a note with a note) needs more colons than they have. Leave a blank line around the `:::` lines.
- Use repo-relative Markdown links between docs pages (`../Placement/README.md`), not absolute URLs.
- When moving a page, add its old address to `aliases` and `moved_from` — broken inbound links otherwise.
- The build checks the Markdown too, such as the cells of the tables and MkDocs syntax left in a page.
- Match the module-header convention exactly: the build rejects a title with an `OrchardCore.*` name. A library lists its NuGet packages under `packages` instead of `features`, and a section about another feature has a `**Feature ID:**` line under its heading.
- Titles, headings, sidebar labels, table headers, tab labels and link texts are in sentence case: only the first word, names and acronyms are capitalized (`## Create a content type`). On-screen names, such as features and menu paths, keep the casing the app shows.
- The site meets WCAG 2.2 AA in light and dark mode. Describe every image, give every video its own `title`, don't skip heading levels, and check the contrast of any color you add to the theme (4.5:1 for text, 3:1 for icons and borders that carry meaning).

## References

- `references/docs-structure.md` — full directory map, navigation, redirects
- `src/docs/contributing/contributing-documentation.md` (repo) — official guide
- `src/docs-site/` — the site: config, navigation, theme, versions
- `AGENTS.md` (repo root) — build commands
