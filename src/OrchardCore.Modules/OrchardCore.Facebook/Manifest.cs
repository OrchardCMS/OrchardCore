using OrchardCore.Facebook;
using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Meta",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Category = "Meta"
)]

[assembly: Feature(
    Id = FacebookConstants.Features.Core,
    Name = "Meta Core Components",
    Category = "Meta",
    Description = "Registers the core components used by the Meta features.",
    EnabledByDependencyOnly = true
)]

[assembly: Feature(
    Id = FacebookConstants.Features.Login,
    Name = "Meta Login",
    Category = "Meta",
    Description = "Authenticates users from Meta.",
    Dependencies =
    [
        FacebookConstants.Features.Core,
        "OrchardCore.Users.ExternalAuthentication",
    ]
)]

[assembly: Feature(
    Id = FacebookConstants.Features.Widgets,
    Name = "Meta Social Plugins Widgets",
    Category = "Meta",
    Description = "Integrates Meta social plugins as predefined widgets",
    Dependencies =
    [
        FacebookConstants.Features.Core,
        "OrchardCore.Widgets",
        "OrchardCore.Recipes.Core",
    ]
)]

[assembly: Feature(
    Id = FacebookConstants.Features.Pixel,
    Name = "Meta Pixel",
    Category = "Meta",
    Description = "Provides a way to enable Meta Pixel tracking for your site."
)]

[assembly: FeatureVideo("OrchardCore.Facebook.Login", "Meta Login: Let Users Sign In With Facebook", "https://www.youtube.com/watch?v=BDSxWTUElDI")]
[assembly: FeatureVideo("OrchardCore.Facebook.Pixel", "Meta Pixel: Track Conversions From Meta Ads", "https://www.youtube.com/watch?v=EWn1usAXo-U")]
