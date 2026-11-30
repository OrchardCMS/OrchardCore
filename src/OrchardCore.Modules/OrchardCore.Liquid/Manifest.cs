using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Liquid",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Category = "Content Management"
)]

[assembly: Feature(
    Id = "OrchardCore.Liquid",
    Name = "Liquid",
    Description = "The liquid module enables content items to have liquid syntax.",
    Dependencies = ["OrchardCore.Liquid.Core"],
    Category = "Content Management"
)]

[assembly: Feature(
    Id = "OrchardCore.Liquid.Core",
    Name = "Liquid Core Services",
    Description = "Provides liquid core services.",
    EnabledByDependencyOnly = true,
    IsAlwaysEnabled = true,
    Category = "Content Management"
)]

[assembly: FeatureVideo("OrchardCore.Liquid", "Liquid: Objects, Filters and Tags in Orchard Core", "https://www.youtube.com/watch?v=CnTlbB-g9EE")]
[assembly: FeatureVideo("OrchardCore.Liquid", "Liquid: Display Content Items, Shapes and Zones", "https://www.youtube.com/watch?v=LqerV-y6Rpc")]
[assembly: FeatureVideo("OrchardCore.Liquid", "Liquid Part and Liquid Field: Content That Runs Templates", "https://www.youtube.com/watch?v=VEhtOhVEmu8")]
