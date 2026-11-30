using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Contents",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Id = "OrchardCore.Contents",
    Name = "Contents",
    Description = "The contents module enables the edition and rendering of content items.",
    Dependencies =
    [
        "OrchardCore.Settings",
        "OrchardCore.Liquid"
    ],
    Category = "Content Management"
)]

[assembly: Feature(
    Id = "OrchardCore.Contents.QuickNavigation",
    Name = "Content Quick Navigation",
    Description = "Adds recently updated content items to the admin quick navigation palette.",
    Dependencies = ["OrchardCore.Contents", "OrchardCore.Admin"],
    Category = "Content Management"
)]

[assembly: Feature(
    Id = "OrchardCore.Contents.VersionPruning",
    Name = "Content Version Pruning",
    Description = "Provides a background task to prune old content item versions.",
    Dependencies = ["OrchardCore.Contents"],
    Category = "Content Management"
)]

[assembly: Feature(
    Id = "OrchardCore.Contents.FileContentDefinition",
    Name = "File Content Definition",
    Description = "Stores Content Definition in a local file.",
    Dependencies = ["OrchardCore.Contents"],
    Category = "Content Management"
)]

[assembly: Feature(
    Id = "OrchardCore.Contents.Deployment.ExportContentToDeploymentTarget",
    Name = "Export Content To Deployment Target",
    Description = "Adds an export to deployment target action to the content items list.",
    Dependencies =
    [
        "OrchardCore.Contents",
        "OrchardCore.Deployment",
        "OrchardCore.Recipes.Core",
    ],
    Category = "Content Management"
)]

[assembly: Feature(
    Id = "OrchardCore.Contents.Deployment.AddToDeploymentPlan",
    Name = "Add Content To Deployment Plan",
    Description = "Adds an add to deployment plan action to the content items list.",
    Dependencies = ["OrchardCore.Contents", "OrchardCore.Deployment"],
    Category = "Content Management"
)]

[assembly: Feature(
    Id = "OrchardCore.Contents.Deployment.Download",
    Name = "View Or Download Content As JSON",
    Description = "View or download content as JSON from the content items list.",
    Dependencies = ["OrchardCore.Contents", "OrchardCore.Deployment"],
    Category = "Content Management"
)]

[assembly: FeatureVideo("OrchardCore.Contents", "Content Items: Create, Edit and Publish", "https://www.youtube.com/watch?v=gQgMKIZpCNY")]
[assembly: FeatureVideo("OrchardCore.Contents", "Content Items List: Search, Filter and Act on Many Items", "https://www.youtube.com/watch?v=c6qgnS49bKQ")]
[assembly: FeatureVideo("OrchardCore.Contents", "Drafts and Versions: Change Content Without Losing the Live Page", "https://www.youtube.com/watch?v=wy2nPHfp2qE")]
[assembly: FeatureVideo("OrchardCore.Contents.VersionPruning", "Content Version Pruning: Remove Old Versions Automatically", "https://www.youtube.com/watch?v=0c7PkSaO4Q4")]
[assembly: FeatureVideo("OrchardCore.Contents.FileContentDefinition", "Content Definition Stores: Keep Types in the Database or a File", "https://www.youtube.com/watch?v=ybiJ2vcaFKc")]
