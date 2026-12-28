using OrchardCore.DisplayManagement.Manifest;
using OrchardCore.Modules.Manifest;

[assembly: Theme(
    Name = "The Blog Theme",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "A theme adapted for blogs.",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/design/themes/",
    Tags = ["Blog", "Bootstrap", "Liquid"]
)]
