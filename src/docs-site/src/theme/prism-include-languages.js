import siteConfig from '@generated/docusaurus.config';

/**
 * Docusaurus removes the Prism global once the languages are added. The Liquid grammar still reads it each time it
 * highlights a block, so it's kept.
 */
export default function prismIncludeLanguages(PrismObject) {
  globalThis.Prism = PrismObject;

  siteConfig.themeConfig.prism.additionalLanguages.forEach((language) => {
    require(`prismjs/components/prism-${language}`);
  });
}
