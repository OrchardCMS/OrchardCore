// @ts-check
import fs from 'node:fs';
import path from 'node:path';
import {DOCS_DIR, SITE_DIR, listFiles, locate} from './plugins/docs-files.mjs';
import {readHistory} from './plugins/git-authors.mjs';
import rehypeAccessibility from './plugins/rehype-accessibility.mjs';
import rehypeContributors from './plugins/rehype-contributors.mjs';
import remarkFeatures from './plugins/remark-features.mjs';
import remarkHeadingIds from './plugins/remark-heading-ids.mjs';
import remarkManuals from './plugins/remark-manuals.mjs';
import remarkTabs from './plugins/remark-tabs.mjs';
import * as prismThemes from './src/prism-themes.mjs';
import {DOCS_BASE, aliasesOfUrl, foldersOf, movedPages, pathOf, releases, versionOptions} from './versions.config.mjs';

const ASSETS = /\.(ai|gif|html|jpe?g|pdf|png|stl|svg|ttf|txt|webp|yml|3mf)$/i;
const REPOSITORY = 'https://github.com/OrchardCMS/OrchardCore';
const GALLERY = 'https://gallery.orchardcore.net/';

// DOCS_VERSIONS=current builds the current docs only, which is much faster while writing. `npm start` does it by default.
const isServing = process.argv.includes('start');
const selection = process.env.DOCS_VERSIONS ?? (isServing ? 'current' : 'all');
const versions = selection === 'all' ? ['current', ...releases] : selection.split(',').map((version) => version.trim());

// Read the Docs builds a preview of a pull request under its own address, and gives it in READTHEDOCS_CANONICAL_URL.
const address = new URL(process.env.READTHEDOCS_CANONICAL_URL || 'https://docs.orchardcore.net/');
const baseUrl = address.pathname.replace(/\/?$/, '/');
const latest = `${DOCS_BASE}/${pathOf('current')}`;

/** @type {import('@docusaurus/types').Config} */
const config = {
  title: 'Orchard Core Documentation',
  tagline: 'Orchard Core is an open-source, modular, multi-tenant application framework and CMS for ASP.NET Core.',
  favicon: 'img/favicon.png',
  titleDelimiter: '-',

  url: address.origin,
  baseUrl,
  trailingSlash: true,

  organizationName: 'OrchardCMS',
  projectName: 'OrchardCore',

  future: {
    v4: true,
    faster: true,
  },

  onBrokenLinks: 'throw',
  onBrokenAnchors: 'throw',

  markdown: {
    // .md pages are plain Markdown, so Liquid's {{ }} and generics such as List<T> need no escaping. A page that needs
    // React components is an .mdx file.
    format: 'detect',
    hooks: {
      onBrokenMarkdownLinks: 'throw',
      onBrokenMarkdownImages: 'throw',
    },
    async parseFrontMatter(params) {
      const result = await params.defaultParseFrontMatter(params);
      const location = locate(params.filePath);

      // Docusaurus takes a page named after its folder, such as users/users.md, for the index of the folder. Here the
      // index is README.md or index.md, and the page has its own address.
      const [name, folder] = (location?.page.replace(/\.mdx?$/, '') ?? '').split('/').reverse();

      if (folder && name.toLowerCase() === folder.toLowerCase()) {
        result.frontMatter.slug ??= `/${location?.page.replace(/\.mdx?$/, '')}`;
      }

      if (location?.root === DOCS_DIR.replaceAll('\\', '/') && !isServing) {
        const page = (await readHistory()).get(location.page);

        if (page) {
          result.frontMatter.page_authors ??= page.authors;
          result.frontMatter.last_update ??= {date: page.date};
        }
      }

      return result;
    },
  },

  i18n: {
    defaultLocale: 'en',
    locales: ['en'],
  },

  headTags: [
    {tagName: 'link', attributes: {rel: 'help', type: 'text/plain', href: `${baseUrl}llms.txt`}},
    {
      tagName: 'script',
      attributes: {type: 'application/ld+json'},
      innerHTML: JSON.stringify({
        '@context': 'https://schema.org',
        '@type': 'WebSite',
        name: 'Orchard Core Documentation',
        url: 'https://docs.orchardcore.net/',
        publisher: {
          '@type': 'Organization',
          name: 'Orchard Core',
          url: 'https://orchardcore.net/',
          sameAs: [REPOSITORY, 'https://twitter.com/OrchardCMS', 'https://www.youtube.com/@OrchardCore'],
        },
      }),
    },
  ],

  clientModules: ['./src/client/menus.js'],

  themes: [
    [
      '@easyops-cn/docusaurus-search-local',
      /** @type {import('@easyops-cn/docusaurus-search-local').PluginOptions} */
      ({
        hashed: true,
        language: ['en'],
        docsRouteBasePath: DOCS_BASE,
        docsDir: '../docs',
        indexBlog: false,
        indexPages: false,
        highlightSearchTermsOnTargetPage: true,
        explicitSearchResultPath: true,
        // The boxes between the manuals and the line about permissions are the same on every page.
        ignoreCssSelectors: ['.oc-crosslink', '.oc-access-note'],
        // One index per manual, so a reader can search both or only one of them, see src/theme/SearchBar. `exclude` is
        // added by our patch (patches/@easyops-cn+docusaurus-search-local+*.patch).
        searchContextByPaths: [
          {label: 'User manual', path: `${latest}/user-manual`},
          // @ts-ignore
          {label: 'Technical manual', path: latest, exclude: [`${latest}/user-manual`]},
        ],
        useAllContextsWithNoSearchContext: true,
      }),
    ],
  ],

  plugins: [
    [
      '@docusaurus/plugin-client-redirects',
      /** @type {import('@docusaurus/plugin-client-redirects').Options} */
      ({
        redirects: [{from: ['/', `/${DOCS_BASE}/`], to: `/${latest}/`}, ...movedPages(versions)],
        createRedirects: aliasesOfUrl,
      }),
    ],
    // The images and downloads of every version keep their own addresses too, for the sites that link to them, next to
    // the copies with a hash in their name that the pages use. llms.txt is also served at the root, where tools look for it.
    function filesPlugin() {
      return {
        name: 'orchardcore-docs-files',
        async postBuild({outDir}) {
          for (const version of versions) {
            const source = version === 'current' ? DOCS_DIR : path.join(SITE_DIR, 'versioned_docs', `version-${version}`);
            const files = listFiles(source).filter((file) => ASSETS.test(file));

            for (const target of foldersOf(version).map((folder) => path.join(outDir, folder))) {
              for (const file of files) {
                await fs.promises.mkdir(path.dirname(path.join(target, file)), {recursive: true});
                await fs.promises.copyFile(path.join(source, file), path.join(target, file));
              }
            }
          }

          const llms = await fs.promises.readFile(path.join(DOCS_DIR, 'llms.txt'), 'utf8');
          await fs.promises.writeFile(path.join(outDir, 'llms.txt'), llms.replace(/\]\((?!https?:|#)/g, `](${REPOSITORY}/blob/main/src/docs/`));
        },
      };
    },
  ],

  presets: [
    [
      'classic',
      /** @type {import('@docusaurus/preset-classic').Options} */
      ({
        docs: {
          path: '../docs',
          routeBasePath: DOCS_BASE,
          sidebarPath: './sidebars.mjs',
          include: ['**/*.{md,mdx}'],
          exclude: ['**/node_modules/**', '**/bin/**', '**/obj/**'],
          // Folder and file names are kept as they are: "1.0.0-beta1" is not "beta1".
          numberPrefixParser: false,
          showLastUpdateTime: true,
          lastVersion: 'current',
          onlyIncludeVersions: versions,
          versions: Object.fromEntries(Object.entries(versionOptions).filter(([version]) => versions.includes(version))),
          editUrl: ({version, docPath, versionDocsDirPath}) =>
            version === 'current' ? `${REPOSITORY}/edit/main/src/docs/${docPath}` : `${REPOSITORY}/edit/main/src/docs-site/${versionDocsDirPath}/${docPath}`,
          beforeDefaultRemarkPlugins: [remarkTabs, remarkHeadingIds, remarkManuals, remarkFeatures],
          rehypePlugins: [rehypeContributors, rehypeAccessibility],
        },
        blog: false,
        pages: false,
        sitemap: {
          // Read the Docs serves its own /sitemap.xml, so this one is announced by robots.txt.
          filename: 'docs-sitemap.xml',
          lastmod: 'date',
          changefreq: null,
          priority: null,
          // Older versions of a page name the latest one as canonical, see src/theme/DocItem/Metadata.
          ignorePatterns: ['/search/', ...releases.map((version) => `/${DOCS_BASE}/${pathOf(version)}/**`)].map((pattern) => baseUrl + pattern.slice(1)),
        },
        theme: {
          customCss: ['./src/css/custom.css'],
        },
      }),
    ],
  ],

  themeConfig:
    /** @type {import('@docusaurus/preset-classic').ThemeConfig} */
    ({
      image: 'img/social-card.png',
      colorMode: {
        respectPrefersColorScheme: true,
      },
      docs: {
        versionPersistence: 'localStorage',
        sidebar: {
          hideable: true,
        },
      },
      navbar: {
        title: 'Orchard Core Documentation',
        logo: {
          alt: 'Orchard Core',
          src: 'img/logo.png',
          href: `/${latest}/`,
          target: '_self',
        },
        items: [
          {type: 'docSidebar', sidebarId: 'userManual', label: 'User manual', position: 'left'},
          {type: 'docSidebar', sidebarId: 'technicalManual', label: 'Technical manual', position: 'left'},
          {href: GALLERY, label: 'Community extensions', position: 'left'},
          {type: 'docsVersionDropdown', position: 'right', dropdownActiveClassDisabled: true},
          {type: 'search', position: 'right'},
          {href: REPOSITORY, position: 'right', className: 'oc-navbar-github', 'aria-label': 'Orchard Core on GitHub'},
        ],
      },
      footer: {
        links: [
          {
            title: 'User manual',
            items: [
              {label: 'Start here', to: `/${latest}/user-manual/`},
              {label: 'Use cases', to: `/${latest}/user-manual/use-cases/`},
              {label: 'Training paths', to: `/${latest}/user-manual/getting-started/training-paths/`},
              {label: 'Glossary', to: `/${latest}/user-manual/glossary/`},
            ],
          },
          {
            title: 'Technical manual',
            items: [
              {label: 'Start here', to: `/${latest}/technical-manual/`},
              {label: 'Getting started', to: `/${latest}/getting-started/`},
              {label: 'Guides', to: `/${latest}/guides/`},
              {label: 'Module reference', to: `/${latest}/reference/`},
            ],
          },
          {
            title: 'Orchard Core',
            items: [
              {label: 'Website', href: 'https://orchardcore.net/'},
              {label: 'Community extensions', href: GALLERY},
              {label: 'Showcase', href: 'https://showorchard.com/'},
            ],
          },
          {
            title: 'Contributing',
            items: [
              {label: 'Contribute to Orchard Core', to: `/${latest}/contributing/`},
              {label: 'Improve these docs', to: `/${latest}/contributing/contributing-documentation/`},
              {label: 'Contributors', to: `/${latest}/community/contributors/`},
            ],
          },
          {
            title: 'Community',
            items: [
              {label: 'GitHub', href: REPOSITORY},
              {label: 'Discord', href: 'https://orchardcore.net/discord'},
              {label: 'YouTube', href: 'https://www.youtube.com/@OrchardCore'},
              {label: 'X (Twitter)', href: 'https://twitter.com/OrchardCMS'},
              {label: 'LinkedIn', href: 'https://www.linkedin.com/groups/13605669/'},
            ],
          },
        ],
        copyright: 'Orchard Core is a project of the .NET Foundation.',
      },
      prism: {
        theme: prismThemes.light,
        darkTheme: prismThemes.dark,
        additionalLanguages: ['bash', 'batch', 'csharp', 'cshtml', 'docker', 'json', 'less', 'liquid', 'markup-templating', 'powershell', 'sql'],
      },
    }),
};

export default config;
