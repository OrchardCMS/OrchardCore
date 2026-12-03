using OrchardCore.Integrations;
using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Integrations",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/administration/integrations/"
)]

[assembly: Feature(
    Id = IntegrationConstants.FeatureId,
    Name = "Integrations",
    Description = "Lets you add and configure integrations with external services, such as email and SMS providers, from Tools > Integrations.",
    Category = "Infrastructure"
)]
