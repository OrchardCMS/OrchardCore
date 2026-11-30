using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Content Types",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "Content Types modules enables the creation and alteration of content types not based on code.",
    Dependencies = ["OrchardCore.Contents"],
    Category = "Content Management"
)]

[assembly: FeatureVideo("OrchardCore.ContentTypes", "Content Types: Model the Content of Your Site", "https://www.youtube.com/watch?v=-wPGXu8ERwU")]
[assembly: FeatureVideo("OrchardCore.ContentTypes", "Content Types: Create a Type and Add Parts and Fields", "https://www.youtube.com/watch?v=7OLZiWph0vs")]
[assembly: FeatureVideo("OrchardCore.ContentTypes", "Content Parts: Create Reusable Groups of Fields", "https://www.youtube.com/watch?v=W1Kl3Lekkvg")]
[assembly: FeatureVideo("OrchardCore.ContentTypes", "Content Type Settings: Creatable, Listable, Draftable and More", "https://www.youtube.com/watch?v=OAoSBQ8vurM")]
[assembly: FeatureVideo("OrchardCore.ContentTypes", "Content Definitions in Code: Migrations and Recipes", "https://www.youtube.com/watch?v=NvF7c7HLinc")]
