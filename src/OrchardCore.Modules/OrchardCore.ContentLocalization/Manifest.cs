using OrchardCore.ContentLocalization;
using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Content Localization",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "Provides a part that allows to localize content items.",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/content/localization/",
    Category = "Internationalization"
)]

[assembly: Feature(
    Id = ContentLocalizationConstants.Features.ContentLocalization,
    Name = "Content Localization",
    Description = "Provides a part that allows to localize content items.",
    Dependencies = ["OrchardCore.ContentTypes", "OrchardCore.Localization"],
    Category = "Internationalization"
)]

[assembly: Feature(
    Id = "OrchardCore.ContentLocalization.ContentCulturePicker",
    Name = "Content Culture Picker",
    Description = "Provides a culture picker shape for the frontend.",
    Dependencies = [ContentLocalizationConstants.Features.ContentLocalization, "OrchardCore.Autoroute"],
    Category = "Internationalization"
)]

[assembly: Feature(
    Id = "OrchardCore.ContentLocalization.Sitemaps",
    Name = "Localized Content Item Sitemaps",
    Description = "Provides support for localized content item sitemaps.",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/search/sitemaps/",
    Dependencies = [ContentLocalizationConstants.Features.ContentLocalization, "OrchardCore.Sitemaps"],
    Category = "Internationalization"
)]
