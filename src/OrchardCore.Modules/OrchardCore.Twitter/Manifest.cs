using OrchardCore.Modules.Manifest;
using OrchardCore.Twitter;

[assembly: Module(
    Name = "Twitter",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/settings/analytics-and-social/",
    Version = ManifestConstants.OrchardCoreVersion,
    Category = "X (Twitter)"
)]

[assembly: Feature(
    Id = TwitterConstants.Features.Twitter,
    Name = "X (Twitter) Integration",
    Category = "X (Twitter)",
    Description = "Provides a TwitterClient and Workflow Activities to integrate with X (Twitter)"
)]

[assembly: Feature(
    Id = TwitterConstants.Features.Signin,
    Name = "Sign in with X (Twitter)",
    Category = "X (Twitter)",
    Description = "Authenticates users with their X (Twitter) Account.",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/users/external-sign-in/",
    Dependencies =
    [
        TwitterConstants.Features.Twitter,
        "OrchardCore.Users.ExternalAuthentication",
    ]
)]
