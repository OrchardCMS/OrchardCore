using OrchardCore.Modules.Manifest;
using OrchardCore.Users;

[assembly: Module(
    Name = "Content Fields",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Category = "Content Management"
)]

[assembly: Feature(
    Id = "OrchardCore.ContentFields",
    Name = "Content Fields",
    Category = "Content Management",
    Description = "Content Fields module adds common content fields to be used with your custom types.",
    Dependencies = ["OrchardCore.ContentTypes", "OrchardCore.Shortcodes"]
)]

[assembly: Feature(
    Id = "OrchardCore.ContentFields.Indexing.SQL",
    Name = "Content Fields Indexing (SQL)",
    Category = "Content Management",
    Description = "Content Fields Indexing module adds database indexing for content fields.",
    Dependencies = ["OrchardCore.ContentFields"]
)]

[assembly: Feature(
    Id = "OrchardCore.ContentFields.Indexing.SQL.UserPicker",
    Name = "Content Fields Indexing (SQL) - User Picker",
    Category = "Content Management",
    Description = "User Picker Content Fields Indexing module adds database indexing for user picker fields.",
    Dependencies =
    [
        "OrchardCore.ContentFields",
        UserConstants.Features.Users,
    ]
)]

[assembly: FeatureVideo("OrchardCore.ContentFields", "Content Fields: Text, Numbers, Dates and Yes or No", "https://www.youtube.com/watch?v=mC1uIlK9bQs")]
[assembly: FeatureVideo("OrchardCore.ContentFields", "Content Fields: Links, Rich Text, Markdown and YouTube Videos", "https://www.youtube.com/watch?v=t495H9BAZVA")]
[assembly: FeatureVideo("OrchardCore.ContentFields", "Field Editors and Display Modes: One Field, Many Faces", "https://www.youtube.com/watch?v=zujP0UIdETM")]
[assembly: FeatureVideo("OrchardCore.ContentFields", "Content Picker and User Picker Fields: Relate Content Items", "https://www.youtube.com/watch?v=6a2SSz2Ky60")]
