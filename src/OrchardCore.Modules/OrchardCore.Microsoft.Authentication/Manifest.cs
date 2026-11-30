using OrchardCore.Microsoft.Authentication;
using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Microsoft Authentication",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion,
    Category = "Microsoft Authentication"
)]

[assembly: Feature(
    Id = MicrosoftAuthenticationConstants.Features.MicrosoftAccount,
    Name = "Microsoft Account Authentication",
    Category = "Microsoft Authentication",
    Description = "Authenticates users with their Microsoft Account.",
    Dependencies =
    [
        "OrchardCore.Users.ExternalAuthentication",
    ]
)]

[assembly: Feature(
    Id = MicrosoftAuthenticationConstants.Features.AAD,
    Name = "Microsoft Entra ID (Azure Active Directory) Authentication",
    Category = "Microsoft Authentication",
    Description = "Authenticates users with their Microsoft Entra ID Account.",
    Dependencies =
    [
        "OrchardCore.Users.ExternalAuthentication",
    ]
)]

[assembly: FeatureVideo("OrchardCore.Microsoft.Authentication.MicrosoftAccount", "Microsoft Account: Sign In With Personal Microsoft Accounts", "https://www.youtube.com/watch?v=0BsXC43cXJ0")]
[assembly: FeatureVideo("OrchardCore.Microsoft.Authentication.AzureAD", "Microsoft Entra ID: Sign In With Work Accounts", "https://www.youtube.com/watch?v=OXEUydnCudc")]
