# Docusaurus or Douze for the Orchard Core docs

**Recommendation: Douze.** The maintainers prefer it, and the reasons an earlier version of this page gave against it are mostly gone: versions, redirects, tabs, dates, authors and a docs theme are now part of the tool, so this site no longer has its own.

- **For Douze:** a clean build of four versions takes about a third of the time and a fifth of the memory, its pages are 3 to 5 times lighter, and it needs only the .NET SDK. The site has about 590 lines of its own with four versions, where the Docusaurus one has about 2,700.
- **For Docusaurus:** it has been public since 2017, has stable releases, a plugin system and a large community. Douze is still at 0.x, and one person writes nearly all of it. That is the risk to accept.

The site is published to GitHub Pages, with the docs of `main` only at first. The docs of the releases follow, from their release branches. Both tools were compared with four versions, and those figures stay valid: with the same pages, taking the versions from branches gave the same 4,110 files.

Measured on 25 December 2026 with Docusaurus 3.10.2 and Douze 0.6.1, on the same machine. The first comparison, of 22 December, used Douze 0.5.5. The Docusaurus site is in the `ma/docs-docusaurus` branch.

## What was compared

- **Same content in both:** the current docs and versions 3.0, 2.2 and 2.1. The Douze site has 944 pages, and the Docusaurus one 942, since `main` was merged only in this branch. The Douze site that was measured is the one of commit 9c8da7092a.
- **Pages:** Douze reads the pages of `src/docs` and `versioned_docs` as they are. Nothing converts them before a build.
- **Both sites work.** Having to write a part ourselves counts against a tool, even when that part is done.

## Comparison

"Ran" means tested on the built sites. The times, sizes, scores, searches and accessibility checks were measured on both on 25 December. For the other rows, Douze was tested again and Docusaurus wasn't, since its version is the one of the first comparison. "Ran, 22 December" wasn't tested again on either. "Read" means taken from documentation or GitHub.

| Criterion | Docusaurus 3.10.2 | Douze 0.6.1 | Better | How checked |
|---|---|---|---|---|
| Clean build, 4 versions | 100 s | 36 s | Douze | Ran |
| Repeated build, 4 versions | 80 s | 1.0 s | Douze | Ran |
| Peak memory, 4 versions | 5.1 GB | 1.0 GB | Douze | Ran |
| Dev server until the first page | 77 s, current docs only | 38 s, every version | Douze | Ran |
| Save until visible in the browser | 1.2 to 2.5 s | 0.8 to 1.2 s | Tie | Ran |
| Page weight, compressed | 353 to 513 KB | 73 to 195 KB | Douze | Ran |
| Lighthouse performance, mobile | 84 to 98 | 97 to 100 | Douze | Ran |
| Versions and version menu | Built in | Built in | Tie | Ran |
| Every published URL, heading anchor and file kept | Yes | Yes | Tie | Ran, all pages |
| Redirects | Official plugin | Built in | Tie | Ran, 1,409 redirects |
| Synced code tabs | Built in, plus our Markdown plugin | Built in | Tie | Ran |
| Code highlighting | Good, in the browser and at build time | Good, at build time only | Douze, slightly | Ran, 22 December |
| Notes, wide tables, videos | Built in | Built in | Tie | Ran |
| Menu, breadcrumbs, table of contents, dark mode, phone layout | Built in | Built in | Tie | Ran |
| Search relevance | The right page is first in 18 | The right page is first in 20 | Tie | Ran, 24 searches |
| Search per version and per manual | Yes, with a third-party plugin we patch | Per version built in, per manual with 26 lines of ours | Douze | Ran |
| Links between the manuals, feature IDs | Our plugins | Our template | Tie | Ran |
| Authors and dates of the pages | Dates built in, authors with our plugin | Built in | Douze | Ran |
| Fails on broken links and anchors | Yes | Yes | Tie | Ran |
| Error messages | Exact source line, long stack traces | Short, every error at once, but the line of a broken link is the one of the HTML | Tie | Ran |
| WCAG 2.2 AA, light and dark | No violation | No violation | Tie | Ran, axe-core |
| SEO tags, sitemap, structured data | Mostly built in | Mostly built in | Tie | Ran, all pages |
| Docs of the releases | A folder per version | A folder per version | Tie | Ran on Douze only, with copies in `main` and with branches |
| Languages needed | JavaScript, React, MDX, CSS | Liquid, YAML, CSS, a little JavaScript | Douze for this team | Read |
| Extending it | Plugins, React components, large ecosystem | Liquid includes and external commands; no plugin API | Docusaurus | Read |
| Our own code, without the menus | About 2,700 lines | About 590 lines, of which 156 publish the releases | Douze | Counted |
| Dependencies | 1,389 npm packages | One .NET tool | Douze | Counted |
| Maturity and community | 67,000 stars, 1,369 contributors, stable releases | 8 stars, 3 contributors, 0.x releases | Docusaurus | Read |

## The gaps of the first comparison

These are the points the first comparison held against Douze, checked again on the built site.

| Gap in Douze 0.5.5 | State with 0.6.1 | Checked by |
|---|---|---|
| We wrote the versions and their menu | Closed: `versions` step and theme | Every version, its menu, banner and aliases, in a browser |
| We wrote the redirects | Closed: `redirects` step, and `aliases` in the front matter of a moved page | 1,409 redirects of the old build, all still there |
| We wrote the tabs | Closed: part of the Markdown step and the theme | Tabs stay in sync in a page, between pages and after a reload, and work with the arrow keys |
| We wrote the theme: menu, breadcrumbs, table of contents, dark mode, phone layout | Closed: `docs` theme. Ours are the colors, the icons of the menu and the boxes between the manuals | Light, dark and 375 px wide |
| We wrote the authors and dates | Closed: `git` step | Against the old build |
| We wrote the sitemap and the SEO tags | Closed for the sitemap, canonical address, title and description. The structured data and the social image are still in our template, 15 lines | The head of the pages |
| A script converted the pages before each build | Closed: the pages are read as they are | The text of 944 pages, 10,477 heading ids and 4,104 files against the old build |
| The preview needed a new run for a new page or menu entry | Closed: a new page shows in about a second and a menu change in about three | Edits while `serve` ran |
| No arrow keys in the search | Closed | In a browser |
| Search put release notes above the right page | Closed, but with 26 lines of ours. Without them, small words such as "a" and "to" still hide the right page. "manage roles" finds its page second | 24 searches |
| `check-links` gives the line of the generated HTML | **Open** ([issue 87](https://github.com/sebastienros/douze/issues/87)). The message names the source file and the link, so it is quick to find | A planted broken link |
| No plugin API | **Open.** A step can run any command, and nothing here needs more | Read |
| No stable release | **Open** ([issue 92](https://github.com/sebastienros/douze/issues/92)) | Read |
| No build on Read the Docs | Not needed any more: GitHub Actions builds the site, and GitHub Pages serves it | Continuous integration |

Eight of the ten issues this work opened in Douze are fixed in 0.6.0 and 0.6.1. The last two are the open ones above.

What is still ours, about 430 lines without the menus:

- `douze.yml`, 85 lines, and the templates, 143 lines: the boxes that link the two manuals, the feature IDs, the header and footer, and checks for pages that are missing from the menu or still have MkDocs syntax.
- `site.css`, 176 lines, for the Orchard Core look, and `search.js`, 26 lines.

Three of the small templates show the version menu, the banner and the canonical address. Douze has this in its theme since a change that isn't released yet, so they can go with the next version.

Docusaurus has gaps of its own:

- The search plugin comes from a third party, and we patch it to filter by manual.
- On 22 December, `npm audit` listed 43 vulnerable packages, 17 of them critical. They run in the build or the dev server and never reach readers, but someone has to triage them.
- Memory grows with each version: four take 5 GB here.

## Measurements

Windows 11 on a virtual machine with 16 threads of an AMD EPYC 7763 and 64 GB, Node.js 24.22 and the .NET SDK of `global.json`. The runs were made one at a time, in alternating rounds, with little else running. These figures can't be compared with those of 22 December, which come from another, busy machine.

| Four versions | Docusaurus 3.10.2 | Douze 0.6.1 |
|---|---|---|
| Clean build | 100 and 103 s, 238 s of CPU | 36 s (34 to 36, 3 runs), 94 s of CPU |
| Repeated build | 70 and 89 s, 214 s of CPU | 1.0 s (0.9 to 2.7, 3 runs), 2 s of CPU |
| Peak memory | 5.1 GB | 1.0 GB |
| Output | 400 MB, 5,212 files | 311 MB, 4,110 files |
| Save until visible in the browser | 1.2 to 2.5 s | 0.8 to 1.2 s |
| Dev server, no cache, until the first page | 77 s, current docs only | 38 s, every version |
| Search index of the current docs, Brotli | 2.4 MB | 0.9 MB |

- Both ran from fresh clones in a temporary folder, where writing files and reading the Git history are slow. In a normal checkout on the same machine, a clean Douze build takes 9 s, and on GitHub Actions 5 s.
- Eight packages of the Docusaurus lock file weren't available for this run and were replaced by the version just before.
- Memory adds up the working sets of all processes, so memory they share is counted more than once.
- Commands: `docusaurus build`, after removing `.docusaurus`, `node_modules/.cache` and `build` for the clean runs, and `dotnet douze build -s .. -w douze.yml`, with an empty or a filled cache folder.

Page weight and Lighthouse 13.9 (mobile, median of 3), from the same local Brotli server:

| Page | Docusaurus: size, score, blocking time | Douze: size, score, blocking time |
|---|---|---|
| Home | 353 KB, 98, 174 ms | 73 KB, 100, 0 ms |
| Manage roles | 434 KB, 92, 131 ms | 148 KB, 100, 30 ms |
| Resources | 379 KB, 87, 456 ms | 91 KB, 100, 1 ms |
| Workflows | 513 KB, 84, 644 ms | 195 KB, 97, 192 ms |
| Release notes 3.0.0 | 401 KB, 92, 362 ms | 100 KB, 100, 76 ms |

Docusaurus sends about 270 to 290 KB of JavaScript on every page, and Douze 4 to 6 KB. Text appears at the same time in both, after about one second.

The searches are 20 common ones, such as "add a content type", and 4 with a typing mistake. The right page comes first in 20 of 24 with Douze and in 18 of 24 with Docusaurus. Most of these searches were also used to adjust ours, so this counts as a tie.

axe-core found no WCAG 2.2 AA violation in 64 views of each site: 16 pages, light and dark, 1,366 and 390 pixels wide.

## Risks

**Douze**

- One person made 263 of the 285 commits that aren't automatic updates. That person is also a core Orchard Core maintainer and wrote Fluid, which we already depend on. It means quick answers and shared Liquid and .NET knowledge, but puts two parts of the project on the same person.
- It had 16 releases in two months and is still at 0.x, so an update can break the site. The version is pinned, and the build checks every link, so a bad update shows before it is published.
- Few others use it: Quartz.NET, Spring.NET and a toolkit for GitHub Actions are the public sites I found outside the author's own projects.
- If it stopped, the pinned version would keep building our site, and the pages stay plain Markdown.

**Docusaurus**

- It depends less on a community than its size suggests: on 22 December, one person had made about 80% of the commits of the last six months.
- Version 4.0 is in development, so a major upgrade is coming, with our patch and theme changes to carry over.
- The team needs some React to change the theme.

## What would lower the risk of Douze

- A stable 1.0 release with a compatibility promise. It has no date: its author wants more use first, says that features will stay, and that the names of steps and options may still change.
- A second maintainer, or a move to the OrchardCMS organization.

The third point of the first comparison, versions, tabs and a docs theme that ship with Douze, is done.

## Hosting

The output is a folder of files in both cases, and one build holds every version, so any static host works. The choice is GitHub Pages: the `publish_docs.yml` workflow builds the site with the .NET SDK and publishes it, without the settings and the limits of another service.

| GitHub Pages allows 1 GB | Docusaurus | Douze |
|---|---|---|
| Four versions | 400 MB | 311 MB |
| The docs of `main` only | Not measured | 78 MB |

## Not verified

- Publishing to GitHub Pages: the workflow runs only on `main`.
- Screen readers; axe-core finds only part of the accessibility problems.
- Firefox and Safari; everything ran in a Chromium browser.
- How Docusaurus handles a new version.

## Try it

From the root of the repository, with only the .NET SDK installed:

```powershell
cd src/docs-site
dotnet tool restore
dotnet douze serve -s .. -w douze.yml
```

Then open `http://localhost:8080/en/latest/`. The Docusaurus site is in the `ma/docs-docusaurus` branch: in the same folder, `npm ci`, `npm run build` and `npm run serve -- --no-open`.
