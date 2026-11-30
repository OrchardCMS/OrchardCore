using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Shortcodes",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Id = "OrchardCore.Shortcodes",
    Name = "Shortcodes",
    Description = "The Shortcodes feature adds shortcode capabilities.",
    Category = "Infrastructure"
)]

[assembly: Feature(
    Id = "OrchardCore.Shortcodes.Templates",
    Name = "Shortcode Templates",
    Description = "The Shortcode Templates feature provides a way to write custom shortcode templates from the admin.",
    Category = "Content",
    Dependencies = ["OrchardCore.Liquid", "OrchardCore.Shortcodes"]
)]

[assembly: FeatureVideo("OrchardCore.Shortcodes", "Shortcodes: Embed Images and Links in Your Text", "https://www.youtube.com/watch?v=fCV1jBAnXmE")]
[assembly: FeatureVideo("OrchardCore.Shortcodes.Templates", "Shortcode Templates: Write Your Own Shortcodes With Liquid", "https://www.youtube.com/watch?v=eTiX2f5VdqI")]
