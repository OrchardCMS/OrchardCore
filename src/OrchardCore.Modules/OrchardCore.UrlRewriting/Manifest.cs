using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "URL Rewriting",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Description = "Enables URL rewriting for incoming requests.",
    Category = "Infrastructure"
)]

[assembly: FeatureVideo("OrchardCore.UrlRewriting", "URL Rewriting: Redirect and Rewrite Requests", "https://www.youtube.com/watch?v=qS6sm_CT4i0")]
