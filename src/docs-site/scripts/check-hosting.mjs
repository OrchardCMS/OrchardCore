/**
 * Runs before the build on Read the Docs. The site holds every version of the docs, under /en/<version>/, so the project
 * has to serve it from the root of the domain: "URL versioning scheme" set to "Single version without translations" in
 * its settings. With another scheme every address would get a second /en/<version>/ prefix and existing links would
 * break. Failing the build keeps the last published docs online instead.
 *
 * Previews of pull requests work with every scheme.
 */
const {READTHEDOCS_CANONICAL_URL: address, READTHEDOCS_VERSION_TYPE: type} = process.env;

if (address && type !== 'external' && new URL(address).pathname !== '/') {
  console.error(
    `Read the Docs serves this version at ${address}, but the site has to be served from the root of the domain.\n` +
      'In the settings of the project, set "URL versioning scheme" to "Single version without translations", then build again.',
  );
  process.exit(1);
}
