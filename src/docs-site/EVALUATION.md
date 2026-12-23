# Docusaurus or Douze for the Orchard Core docs

**Recommendation: Douze is the better fit for docs.orchardcore.net if the team accepts a tool without a stable release. If not, use Docusaurus.** Both tools can publish the whole site with every must-have; this branch proves it for Douze.

- **For Douze:** a clean build of four versions takes 22 seconds instead of 107 and a quarter of the memory, its pages are 4 to 8 times lighter, and it uses Liquid, YAML and .NET, which the team knows, instead of React and about 1,400 npm packages. The versions, tabs, redirects and theme it lacks are written, and take less code than what the Docusaurus site needed.
- **For Docusaurus:** it has been public since 2017 and has a large community, and it maintains the versions, menus and tabs for us. Douze has been public for two months, has no stable release and depends on one person.

An earlier version of this page recommended Docusaurus. It gave too much weight to what isn't built into Douze, since that work is done, and the build on Linux was still open. Two conditions remain before the site goes live with Douze: a build on Read the Docs that works, and the agreement of the author of Douze to support this use.

Measured on 22 December 2026 with Docusaurus 3.10.2 and Douze 0.5.5, before the Douze site replaced the Docusaurus one in `src/docs-site`. The Docusaurus site is in the `ma/docs-docusaurus` branch.

## What was compared

- **Same content in both:** 942 pages, which are the current docs (325) and versions 3.0 (217), 2.2 (201) and 2.1 (199).
- **Source used:** the pages of the `ma/docs-docusaurus` branch, not the MkDocs pages of `main`. Douze reads `:::note` and `::::tabs` as they are, so no page needs new syntax. The MkDocs pages use `!!!`, `???` and `===` in about 170 files, which neither tool reads, so that conversion is needed for both and is already done.
- **Conversion:** `scripts/prepare.mjs` writes a copy to `_content` and changes nothing in `src/docs`.
- **The existing Docusaurus work isn't an argument here.** It only counts under [migration cost](#migration-cost).

## Comparison

"Ran" means tested on both built sites. "Read" means taken from documentation or GitHub.

| Criterion | Docusaurus | Douze | Better | How checked |
|---|---|---|---|---|
| Clean build, 4 versions | 107 s | 22 s | Douze | Ran |
| Repeated build, 4 versions | 71 s | 1.2 s | Douze | Ran |
| Save until visible in the browser | 0.5 s | 0.5 s | Tie | Ran |
| Dev server start | 32 s | 3.5 s | Douze | Ran |
| Peak memory, 4 versions | 5.5 GB | 1.2 GB | Douze | Ran |
| Page weight, compressed | 461 to 769 KB | 72 to 191 KB | Douze | Ran |
| Lighthouse performance, mobile | 83 to 93 | 100 | Douze | Ran |
| Versions and version selector | Built in | We write it | Docusaurus | Ran |
| Every published URL, heading anchor and file kept | Yes | Yes | Tie | Ran, all 942 pages |
| Redirects | Official plugin | We write it (19 lines) | Docusaurus | Ran |
| Synced code tabs | Built in, plus our Markdown plugin | We write it | Docusaurus | Ran, 17 of 17 groups |
| Code highlighting | Good, in the browser and at build time | Good, at build time only | Douze, slightly | Ran, every code block of the current docs |
| Notes, cards, wide tables, videos | Built in, styled | Notes built in, styles are ours | Docusaurus | Ran |
| Menu, breadcrumbs, table of contents, dark mode, phone layout | Built in | We write the HTML and CSS | Docusaurus | Ran |
| Search relevance | Better on task questions | Better with typos | Docusaurus, slightly | Ran, 12 searches |
| Search download, current docs | 2.4 MB | 0.8 MB | Douze | Ran, Brotli |
| Search per version and per manual | Yes, with a third-party plugin we patch | Yes, built-in step | Douze | Ran |
| Manual boxes, feature IDs, authors, dates | Our plugins | Our script and layout | Tie | Ran |
| Fails on broken links and anchors | Yes | Yes | Tie | Ran |
| Error messages | Exact source line, long stack traces | Short, every error at once, but the line is of the HTML | Tie | Ran, 4 broken pages |
| WCAG 2.2 AA, light and dark | No violation | No violation | Tie | Ran, axe-core on 64 page views each |
| SEO tags, sitemap, structured data | Mostly built in | We write them (all present) | Docusaurus | Ran, all pages |
| New version for a release | Works | Works, same script | Tie | Ran with a test 4.0 on Douze only |
| Languages needed | JavaScript, React, MDX, CSS | Liquid, YAML, CSS, a little JavaScript | Douze for this team | Read |
| Extending it | Plugins, React components, large ecosystem | Liquid includes and external commands; no plugin API | Docusaurus | Read |
| Dependencies | 1,389 npm packages, 272 MB | One executable, 101 MB | Douze | Ran |
| Maturity and community | 67,000 stars, 1,369 contributors | 7 stars, 3 contributors | Docusaurus | Read |

## Measurements

The machine is a Core i7-13700HX (24 threads, 32 GB) with Windows 11, Node 24.18 and .NET SDK 11.0.101.

**The machine was not idle.** Builds from other sessions kept the processor 30 to 100% busy the whole time, so wall-clock times are longer than they would be and vary a lot. The runs were made one at a time, in alternating rounds, so both tools met similar load. CPU time is the more dependable column. The gaps are far larger than the noise.

| Median of 3 to 5 runs | Docusaurus | Douze, with the conversion script |
|---|---|---|
| Clean build, current docs | 66 s (55 to 72), 93 s CPU | 5.7 s, 8 s CPU |
| Repeated build, current docs | 35 s (27 to 49), 79 s CPU | 0.4 s without the script |
| Clean build, 4 versions | 107 s (72 to 116), 198 s CPU | 22 s, 20 s CPU |
| Repeated build, 4 versions | 71 s (45 to 92), 158 s CPU | 1.2 s without the script |
| Clean build, 4 versions, two cores (1 run) | 137 s, 4.1 GB | 20 s, 1.1 GB |
| Peak memory, current docs / 4 versions | 2.7 GB / 5.5 GB | 0.6 GB / 1.2 GB |
| Dev server until the first page shows, no cache / cache | 31.9 s / 32.8 s | 3.5 s / 3.1 s |
| Save until visible in the browser | 0.54 s | 0.55 s, or 0.44 s through the script |
| Install with empty caches | 26.8 s | 6.5 s |
| Output, 4 versions | 408 MB, 5,212 files | 311 MB, 4,095 files |

- Clean Douze times are the script (3 s for the current docs, 9 s for all) plus the build (2.7 s and 13 s). A real move would drop most of the script.
- Memory adds up the working sets of all processes, so memory they share is counted more than once.
- Commands: `docusaurus build` with `DOCS_VERSIONS=current` or without it, after removing `.docusaurus` and `node_modules/.cache` for the clean runs; `node scripts/prepare.mjs [--versions latest]` and `dotnet douze build` with an empty or a filled cache folder.

Page weight and Lighthouse 13.9 (mobile, median of 3) from the same local Brotli server:

| Page | Docusaurus: size, score, blocking time | Douze: size, score, blocking time |
|---|---|---|
| Home | 461 KB, 93, 318 ms | 72 KB, 100, 0 ms |
| Manage roles | 599 KB, 90, 189 ms | 143 KB, 100, 50 ms |
| Resources | 623 KB, 83, 597 ms | 82 KB, 100, 0 ms |
| Workflows | 769 KB, 92, 356 ms | 191 KB, 100, 90 ms |
| Release notes 3.0.0 | 582 KB, 85, 606 ms | 96 KB, 100, 11 ms |

Docusaurus sends about 280 KB of JavaScript on every page, and Douze 3 KB. Text appears slightly earlier in Docusaurus (0.9 to 1.1 s against 1.0 to 1.4 s). *Manage roles* also shifts while it loads in Docusaurus (0.16, where 0.1 is the limit for good); Douze has no shift.

## SEO

There is no real difference in what a search engine sees. In both sites, all 942 pages have their full text without JavaScript, one `h1`, a title, a description, a canonical address, Open Graph and Twitter tags with an image, and structured data. Both have a sitemap of the same 325 current pages with dates, a `robots.txt`, a real 404 page and working redirects.

- Docusaurus gives most of this without work. In Douze, every tag is in our template, so we could also break it. I did: two SEO mistakes in my template were only found by checking.
- Douze pages are lighter, which helps the page speed signals.
- Redirects are HTML pages in both, because the host serves files only. A host with real 301 redirects would be better for either tool.

## What Douze lacks

Built for this evaluation, in about 1,230 lines (`douze.yml`, `_includes`, `static`, `scripts`), because Douze has no version of it: the theme, versions and selector, redirects, tabs, table of contents, breadcrumbs, dark mode, authors and dates, and the sitemap. The Docusaurus site has about 2,700 lines of its own without its menu, so "built in" did not mean less code for us. It does mean that the hard parts are maintained by others.

Still open:

| Gap | Work to close it |
|---|---|
| The build on Read the Docs was not tried. On Linux, GitHub Actions builds every version in 9 seconds | Small, but do it first |
| Search puts release notes above the right page for "manage roles" and "add a content type" | Small: weights, or leaving the release notes out |
| The search box has no arrow-key selection | Small: Douze's own search UI has it |
| Editing runs through the script, which only watches pages; a new page or menu entry needs a new run | Medium: move the pages, see below |
| `check-links` gives the line of the generated HTML | Needs a change in Douze |
| No plugin API: anything beyond Liquid runs as an external command | Can't be closed by us |

Docusaurus has gaps of its own:

- The search plugin comes from a third party, and we patch it to filter by manual.
- `npm audit` lists 43 vulnerable packages, 17 of them critical. The critical ones come from `tinypool` and `websocket-driver`, which run in the build or the dev server and never reach readers. It is still noise that someone has to triage.
- Memory grows with each version. Read the Docs allows 7 GB and 15 minutes. Two cores needed 4.1 GB, so there is room today, but we should watch it, or stop building the oldest versions.

## Migration cost

From where the Docusaurus branch is now, moving to Douze would mean:

1. **Pages:** rename 166 `README.md` files to `index.md` and fix 609 links to them, or keep the script. Add an explicit id to 112 headings, make 261 image and file links absolute, turn 12 second titles into subtitles and escape braces in 5 places. The script already does all of this and could write it once. Renaming affects every open docs pull request.
2. **Older versions:** the same script handles them.
3. **Theme:** finish and own the HTML, CSS and JavaScript in this folder.
4. **Automation:** the scripts that cut a version and read authors don't depend on Docusaurus and were reused as they are. The two workflows and `.readthedocs.yaml` need new commands.
5. **Contributor docs and skills** need rewriting.

Going from Douze to Docusaurus later would cost about the same. The pages stay plain Markdown in both directions, so neither choice locks us in, as long as we keep React components out of the pages.

## Hosting

| Host | Docusaurus | Douze |
|---|---|---|
| Read the Docs | Set up in the branch. The URL scheme has to be "Single version without translations"; not tried on the real project | Should work, but Read the Docs has no .NET option, so `.readthedocs.yml` installs the SDK first. Not tried |
| GitHub Pages | Fits: 408 MB of 1 GB | Fits: 311 MB. Douze has a recipe |
| Azure Static Web Apps | Over the 250 MB of the free plan, under the 500 MB of the standard plan | The same |
| Cloudflare Pages | Fits: under 20,000 files | Fits |

The output is a folder of files in both cases, so hosting doesn't decide anything. The figures for Azure and Cloudflare come from a search of their docs, and weren't tested.

## Risks

**Docusaurus**

- It depends less on Meta's community than its size suggests: one person made about 80% of the commits of the last six months.
- Version 4.0 is in development, so a major upgrade is coming, with our patch and theme overrides to carry over.
- The team needs some React to change the theme.

**Douze**

- One person wrote 237 of its 248 commits. The author is also a core Orchard Core maintainer and wrote Fluid, which we already depend on. That means quick answers and shared Liquid and .NET knowledge. It also puts two parts of the project on the same person.
- It had 14 releases in two months and is still at 0.x, so changes that break us are likely. Outside the author's own projects I found one public site that uses it.
- If it stopped, a pinned executable would keep building our site, probably for years, with no npm packages going out of date. We couldn't easily fix it ourselves.
- Its quality is good for its age: 842 tests, thorough docs, and no blocking bug in this evaluation.

## What would lower the risk of Douze

- a stable 1.0 release with a compatibility promise;
- a second maintainer, or a move to the OrchardCMS organization;
- versions, tabs and a docs theme that ship with Douze or as a shared starter, so we don't own them.

## Not verified

- Builds of either site on Read the Docs.
- Timings on an idle machine.
- Screen readers; axe-core finds only part of the accessibility problems.
- Firefox and Safari; everything ran in Chrome.
- How Docusaurus handles a new version, beyond the script and workflow in the branch.

## Try it

Both sites have the same addresses, such as `/en/latest/`, `/en/latest/reference/modules/Resources/` and `/en/stable/`. Run each block from the root of the repository.

Douze with every version, in this branch, at `http://localhost:3000/en/latest/`:

```powershell
cd src/docs-site
npm run build
npm run serve
```

`npm start` previews the current docs only, with live updates.

Docusaurus with every version, in the `ma/docs-docusaurus` branch, at the same address:

```powershell
cd src/docs-site
npm ci
npm run build
npm run serve -- --no-open
```

One docs mistake turned up on the way: the last table of `reference/modules/AutoSetup` has three columns but two in its separator row, so Docusaurus shows it as text in every version. Douze renders it.
