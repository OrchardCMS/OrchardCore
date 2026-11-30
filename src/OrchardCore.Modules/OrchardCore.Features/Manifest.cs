using OrchardCore.Features;
using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Features",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Id = FeaturesConstants.FeatureId,
    Name = "Features",
    Description = "The Features module enables the administrator of the site to manage the installed modules as well as activate and de-activate features.",
    Dependencies = ["OrchardCore.Resources"],
    Category = "Infrastructure",
    DocumentationUrl = "https://docs.orchardcore.net/en/latest/user-manual/getting-started/features/",
    IsAlwaysEnabled = true
)]

[assembly: FeatureVideo(FeaturesConstants.FeatureId, "Features: Enable and Disable What Your Site Uses", "https://www.youtube.com/watch?v=BmreMHrfixM")]
[assembly: FeatureVideo(FeaturesConstants.FeatureId, "Features: Dependencies and Features That Enable Others", "https://www.youtube.com/watch?v=3tyO-8nl5EQ")]
