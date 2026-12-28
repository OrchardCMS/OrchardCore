using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Rate Limits",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/settings/security/",
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Id = "OrchardCore.RateLimits",
    Name = "Rate Limits",
    Description = "Provides a way to manage rate limiting to the website.",
    Category = "Security",
    Priority = "-100", // Ensure that the Rate Limits feature is loaded before other features that may depend on it.
    After =
    [
        "OrchardCore.Tenants.FileProvider",
    ],
    Before = 
    [
        "OrchardCore.Api.GraphQL",
        "OrchardCore.Seo",
    ]
)]
