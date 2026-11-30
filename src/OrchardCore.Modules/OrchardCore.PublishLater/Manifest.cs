using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Publish Later",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "The Publish Later module adds the ability to schedule content items to be published at a given future date and time.",
    Dependencies = ["OrchardCore.Contents"],
    Category = "Content Management"
)]

[assembly: FeatureVideo("OrchardCore.PublishLater", "Publish Later and Archive Later: Schedule Your Content", "https://www.youtube.com/watch?v=_s-RUUfGr_o")]
