---
aliases:
  - ../topics/docs-contributions/
  - ../guides/contributing/contributing-documentation/
moved_from: /guides/contributing/contributing-documentation/
---

# Contributing to the Orchard Core documentation

First of all, thank you for thinking about contributing to the docs! This is especially valuable while you're still new to Orchard because your experiences and revelations can help other newcomers a lot. Be sure to check out [the general contribution docs](README.md) first.

The [Orchard Core documentation site](https://docs.orchardcore.net/) is built with [Douze](https://sebastienros.github.io/douze/) and served from [GitHub Pages](https://docs.github.com/en/pages). The pages are Markdown files under `src/docs`, and the site that shows them (its configuration, navigation and theme) is under `src/docs-site`.

:::info

Are you looking for information on contributing code? Head over to [here](contributing-code.md) instead.

:::

:::tip

If you're looking for ideas on what to improve in the Orchard Core documentation, check out the [documentation issues](https://github.com/OrchardCMS/OrchardCore/labels/documentation).

:::

## The user manual and the technical manual

The documentation has two manuals, for two kinds of readers. Before you write, decide which one your change belongs to; a change to Orchard Core often needs both.

| Manual | User manual | Technical manual |
| --- | --- | --- |
| **Reader** | Editors, content managers, site builders and administrators who work in the admin screens in the browser. | Developers and IT teams who install, configure, host and extend Orchard Core. |
| **Folder** | `src/docs/user-manual/` | Everything else: `getting-started/`, `guides/`, `topics/`, `reference/`, `releases/`, `contributing/`, `community/` |
| **Content** | One task at a time: where the screen is in the admin menu, numbered steps with the exact labels shown on screen, what each field does, the permission and the feature it needs. | Modules and features, configuration (`appsettings.json`, environment variables), recipes and recipe steps, APIs, extension points, code samples, deployment and hosting. |
| **Never** | Code, JSON, `appsettings.json`, recipes or command lines. When a task needs a developer or IT, say so in one sentence and link the technical manual. | Step-by-step admin instructions that duplicate the user manual: link to it instead. |

### Keep the docs honest

Both manuals describe the current code, not memory or older docs. Before you write or change a page:

- Take menu paths from the module's `AdminMenu.cs` and button and field labels from its Razor views (the text in `T["..."]`), and copy them exactly, case included.
- Write a menu path as one bold run with an arrow between the labels, like **Settings → Security → User login**: never `>`, `->` or italics, and never one bold run per label.
- Take permission names from the module's permission provider: the role editor shows each permission's description, so write the description.
- Take feature names and ids from the module's `Manifest.cs`, as shown in **Tools → Features**.
- Check defaults, required fields and behavior in the drivers, controllers and settings classes, and on a locally running site when in doubt.
- Describe the current behavior, without "new", "now" or version wording. What changed between versions belongs in the [release notes](../releases/3.0.1.md).

### When you change code

Update the docs in the same pull request as the code:

1. **Admin screens, menus, labels, settings, permissions or features changed?** Update the user manual page that covers them. `user-manual/getting-started/features.md` lists every feature with its user manual page; a new feature needs a row there and a section on the right page.
2. **Configuration, APIs, recipes, extension points or behavior for developers changed?** Update the module's page under `reference/modules/` or the matching guide or topic.
3. **A new module or feature?** Document it in both manuals: the technical manual page (see [Adding docs for a new extension or topic](#adding-docs-for-a-new-extension-or-topic)) and the user manual task pages for its admin screens.
4. **Something removed or renamed?** Search both manuals for the old name, menu path and label, and fix every page.

### Writing a user manual page

Each page starts with front matter, then a title equal to the `title`, a short introduction, and a **Menu / Permission / Feature** table:

```markdown
---
title: Users
description: Add people to the site, reset their passwords, and give them roles.
technical_manual:
  - reference/modules/Users/README.md
---

# Users

Every person who signs in has a user account. This page explains how to add and manage them.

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

- Use task headings that start with a verb, such as "Add a user", in sentence case.
- Write one action per step, and bold the exact labels shown on screen, with the casing described in [Writing UI text](writing-ui-text.md). Use **Click** for buttons, **Choose** for lists and menus, **Tick** and **Clear** for checkboxes, and **Type** for text.
- List the related technical manual pages in `technical_manual`, as paths relative to `src/docs/`. The site adds a "For developers and IT" box to the page, a box linking back to it at the top of each of those technical manual pages, and a short line about missing menus under the Menu / Permission / Feature table. Don't write these boxes yourself.
- Show the main screens, following the [Screenshots](#screenshots) specification.
- Add the page to `src/docs-site/_data/sidebars/latest-user.yml`, in the section that matches the job, and use the page title as its label.

## Editing documentation pages

First, clone the repository using the command `git clone https://github.com/OrchardCMS/OrchardCore.git` and checkout the `main` branch. You can find the documentation files under the `src/docs` folder.

If you open the Orchard Core solution (`OrchardCore.sln` in the root) in Visual Studio or another IDE then you'll be able to browse the files in the `OrchardCore.Docs` project under the `docs` solution folder. If you use a Markdown editor (IDEs usually have built-in support for it, including Visual Studio) then you'll see all the Markdown formatting and embedded images in a WYSIWYG manner, and links will work too.

- To embed YouTube videos, be sure to tick "Enable privacy-enhanced mode." when generating the embed code (this will create a code that references youtube-nocookie.com).
- The videos of the [Orchard Core YouTube channel](https://www.youtube.com/@OrchardCore) are made in [OrchardCore.Videos](https://github.com/OrchardCMS/OrchardCore.Videos). A page shows one with a `<!-- video:<slug> -->` comment followed by its embed code; keep the comment, because it is how the embed code is updated when the video gets a new version.
- If you rename or move a documentation page, external links to it will break. Please list the old address in the front matter of the page, which sends its visitors to the new one. For a page that moved from `resources/branding` to `reference/branding`, `aliases` starts from the folder that holds the page, and `moved_from`, which matches the page with its old address in other versions of the docs, from the root of the docs:

    ```yaml
    ---
    aliases: ../resources/branding/
    moved_from: /resources/branding/
    ---
    ```

## Adding docs for a new extension or topic

Do the following if you're adding docs for a newly developed extension, or if you add some other completely new topic (in which case adapt it to the section you add the topic to):

1. Add a folder under `reference/modules` with the same name as the module's project without `OrchardCore.`. E.g. for `OrchardCore.AuditTrail` use `AuditTrail`.
2. Add a `README.md` file to it, following the format of existing such files. Its title is the name of the module, and its [feature IDs](#feature-ids) are listed in its front matter. There, add an overview of the extension's features, configuration, embed demo videos.
3. Link to the `README.md` file from `reference/modules/README.md`.
4. Add the page to the navigation, in `src/docs-site/_data/sidebars/latest-technical.yml`.
5. If the module contains content parts, also link the `README.md` file from `reference/modules/ContentParts/README.md`.

## Screenshots

User manual pages show the screens they describe. Every screenshot follows the same specification, so they look the same on every page, and `.scripts/docs/screenshots.cs` takes them all:

| | |
| --- | --- |
| **Window** | 1280x800 at a device scale of 1: the whole browser window, with the admin menu. A long editor may capture the whole page, cut at 1600 pixels. |
| **Look** | Light mode with the Gray admin scheme, `en-US`, the admin menu as on a fresh visit, nothing focused or hovered. |
| **Site** | Set up with the Blog recipe, with **Display titles in top bar** checked and the **Menu** actions layout in **Settings → Admin**, signed in as `admin`, with the features of the page turned on and sample data so lists aren't empty. A guide that sets up a site of its own is taken in a tenant, or on a second site with `--site`, as the comments of its shots describe. No personal data or secrets. |
| **File** | WebP at quality 82, under 150 KB, named after the screen in lowercase kebab case, in the `images` folder next to the page. |
| **Page** | Right after the paragraph that introduces the screen, with alt text that says which screen it is. No arrows, highlights or crops. |

To add or retake screenshots:

1. Run a local site set up with the Blog recipe (see [Running the documentation site locally](#running-the-documentation-site-locally) for the docs themselves).
2. Add the screen to `shots` in `.scripts/docs/screenshots.cs`: the image file and the address of the screen.
3. Run `dotnet run .scripts/docs/screenshots.cs -- --url <site address> --password <admin password>` from the root of the repository. It only needs the .NET SDK. Add `--only <name>` to take only the shots whose file contains that name. The script uses Microsoft Edge: add `--browser chrome` to use Google Chrome, or `--browser chromium` to download and use the Chromium of Playwright.
4. Add the image to the page with `![Alt text](images/<name>.webp)`, and commit it.

When a change alters a screen that has a screenshot, retake it in the same pull request.

## Casing

Write everything in sentence case: page titles, headings, menu entries of the site, table headers, tab labels, titles of notes and link texts. Only the first word, names and acronyms start with a capital: `## Create a content type`, `## Azure Blob Storage`, `## Reset the Lucene index`. The rules are the ones of [Writing UI text](writing-ui-text.md).

The exact name of something on screen keeps the casing it has there, such as the name of a feature (**Admin Templates**), a workflow activity (**Create Content Task**) or a menu path (**Tools → Features**). Changing the casing of a heading doesn't change its address.

## Accessibility

The site follows [WCAG 2.2](https://www.w3.org/TR/WCAG22/) at level AA, in light and dark mode. Most of it is taken care of by the theme. When you write a page:

- Describe every image in its alt text: which screen it is and what it shows. The build fails on an image without a description.
- Give every video its title, in the `title` attribute of its embed code: `title="Admin Menus: Add Your Own Links to the Admin Navigation"`, not `title="YouTube video player"`. The build checks it too.
- Don't skip heading levels: a `###` heading belongs under a `##` one.
- Write links that say where they lead, rather than "here" or "this link".
- Don't rely on color alone to tell things apart.

## Markdown syntax

Pages are plain Markdown, with tables, task lists and HTML. Liquid's `{{ }}` and generics such as `List<T>` need no escaping. The site adds a few blocks:

### Feature IDs

The ID of a feature, such as `OrchardCore.Templates`, is a technical name, so it isn't part of a title. List the features a page is about in its front matter, with the IDs and names of the module's `Manifest.cs`, and the page shows them under its title:

```markdown
---
features:
  OrchardCore.Templates: Templates
  OrchardCore.AdminTemplates: Admin Templates
---

# Templates
```

A page about a library, which isn't a feature, lists its NuGet packages instead:

```markdown
---
packages:
  - OrchardCore.Data
---
```

A section about another feature gives its ID in the line under its heading: `**Feature ID:** `, then the ID as code.

### Notes

`note`, `tip`, `info`, `warning` and `danger` show a box. A title is optional:

```markdown
:::warning[Back up the database first]

Something that can bite.

:::
```

### Samples in several languages

A code group shows the same sample in several languages, each in its own tab. The `title` of a sample is the label of its tab. Choosing a tab chooses it in every group with the same tabs, on every page, so always use the labels `Liquid` and `Razor`, in this order:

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

### Tabs

When a tab needs more than one sample, such as text or a list, use tabs. The outer block has one more colon than the blocks inside:

````markdown
::::tabs

:::tab[Windows]

Install the SDK with the installer.

:::

:::tab[Linux]

Install the SDK with the package manager.

:::

::::
````

### Cards

A list in a `<div class="oc-cards">` shows a card for each item, for the landing page of a manual. A title that is a link makes the whole card clickable. The icon is one of `src/docs-site/static/assets/icons`:

```markdown
<div class="oc-cards">

- <span class="oc-card-icon oc-menu-icon--rocket"></span> **[Getting started](getting-started/index.md)**

  Find your way around the admin, sign in, and understand roles and permissions.

</div>
```

### Code

Always name the language of a code block. `title="Startup.cs"` shows a file name above it, and `{2,4-6}` highlights lines:

````markdown
```csharp title="Startup.cs" {2}
public override void ConfigureServices(IServiceCollection services)
    => services.AddScoped<IMyService, MyService>();
```
````

The build checks that the JSON, XML, YAML and command line samples are well formed. Use `jsonc` for JSON with comments, and add `nocheck` after the language of a sample that isn't complete on purpose, such as one with `...`:

````markdown
```json nocheck
{ "name": "content", "data": [ ... ] }
```
````

### Code of the repository

When a sample is code of the repository, such as the default template of a shape or an interface, import it instead of copying it, so that it can't become out of date. Write `<<<` and the path of the file on a line of its own. The path starts with `@/`, which is the root of the repository:

```markdown
<<< @/src/OrchardCore.Modules/OrchardCore.Taxonomies/Views/TermItem.cshtml
```

A label after the path, such as `[Razor]`, is the title of the sample. It names the tab in a code group. `{2,4-6}` highlights lines, like for the other samples.

To import a part of a file, put it between two comments and add the name of the region to the path, such as `UpperCaseExpressionProvider.cs#expression-provider`. The comments aren't shown in the sample:

```csharp
// begin-snippet: expression-provider
services.AddWorkflowExpressionProvider<UpperCaseExpressionProvider>();
// end-snippet
```

- Import files of `src/OrchardCore*` and `test/OrchardCore.Tests.Modules`: a change to these folders builds the docs again, and the build fails when an imported file or region is missing.
- Add regions to the sample modules of `test/OrchardCore.Tests.Modules` only, not to the code of Orchard Core.
- Write the sample in the page when it's simpler than the real code, or when it's explained line by line.
- GitHub shows the path instead of the code when you read the page there.

### Links

Link to another page by its file, such as `[Placement](../Placement/README.md#format)`: the build checks that the page and the heading exist. The id of a heading is its text in lower case, with hyphens for spaces and without punctuation.

## Running the documentation site locally

You can get the full docs.orchardcore.net experience locally too. If you are looking to contribute a substantial amount of docs then please do run the site locally to make sure what you write will actually look like it should.

1. Install the .NET SDK that Orchard Core needs. The site doesn't need anything else.
2. Open a command line in the `src/docs-site` folder of your clone of the repository.
3. Run `dotnet tool restore`, which installs Douze in the version of the site.
4. Run `dotnet douze serve -s .. -w douze.yml`, and open `http://localhost:8080/en/latest/`. The site shows your changes as you save them, and errors such as a broken link in the command line.

Before you push, run `dotnet douze -s .. -w douze.yml`: it fails on broken links, missing images, samples that aren't well formed and pages that aren't in the navigation, like the check of your pull request.

## Publishing

The site shows the docs of the `main` branch, at `/en/latest/`. When a change to the docs, or to the code they import samples from, is merged to `main`, the **Publish Documentation** workflow builds the site and publishes it. If the build fails, the docs that are online stay as they are.

For AI tools, the site has a Markdown copy of each page, at the address of the page followed by `index.html.md`, and `https://docs.orchardcore.net/llms.txt` lists the main ones. That list is `src/docs/llms.txt`.

The site doesn't have the docs of each release. Their addresses, such as `/en/stable/` and `/en/2.2/`, open the same page of the docs of `main`. To read the docs of a release, open the `src/docs` folder of its tag on GitHub, such as [the one of 3.0.2](https://github.com/OrchardCMS/OrchardCore/tree/v3.0.2/src/docs).

## Submitting a pull request and gathering feedback

This happens in the same way as for code contributions, [see there](contributing-code.md).