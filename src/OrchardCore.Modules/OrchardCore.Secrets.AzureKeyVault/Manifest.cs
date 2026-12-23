using OrchardCore.Modules.Manifest;

[assembly: Module(
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/settings/secrets/",
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Name = "Secrets - Azure Key Vault",
    Id = "OrchardCore.Secrets.AzureKeyVault",
    Description = "Provides Azure Key Vault integration for storing and retrieving secrets.",
    Category = "Security",
    Dependencies = ["OrchardCore.Secrets"]
)]
