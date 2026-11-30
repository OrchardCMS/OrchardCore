using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Flows",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Id = "OrchardCore.Flows",
    Name = "Flows",
    Description = "Provides a content part allowing users to edit their content based on Widgets.",
    Dependencies = ["OrchardCore.Widgets"],
    Category = "Content"
)]

[assembly: FeatureVideo("OrchardCore.Flows", "Flow Part: Build Pages From Widgets", "https://www.youtube.com/watch?v=kuIT3d1zubg")]
[assembly: FeatureVideo("OrchardCore.Flows", "Bag Part: Embed Content Items Inside a Content Item", "https://www.youtube.com/watch?v=EBz1f1Bgcgw")]
[assembly: FeatureVideo("OrchardCore.Flows", "Flow and Bag Parts: Templates and Alternates for Their Widgets", "https://www.youtube.com/watch?v=bWLqMEdn8ec")]
