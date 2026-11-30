using OrchardCore.GitHub;
using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "GitHub",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Category = "GitHub"
)]

[assembly: Feature(
    Id = GitHubConstants.Features.GitHubAuthentication,
    Name = "GitHub Authentication",
    Category = "GitHub",
    Description = "Authenticates users with their GitHub Account.",
    Dependencies =
    [
        "OrchardCore.Users.ExternalAuthentication",
    ]
)]

[assembly: FeatureVideo("OrchardCore.GitHub.Authentication", "GitHub Sign-In: Let Developers Sign In With GitHub", "https://www.youtube.com/watch?v=1NYmVLhTuQA")]
