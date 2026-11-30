using OrchardCore.Modules.Manifest;
using OrchardCore.OpenId;

[assembly: Module(
    Name = "OpenID Connect",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Id = OpenIdConstants.Features.Core,
    Name = "OpenID Connect Core Services",
    Description = "Provides the foundational services for all OpenID Connect features.",
    Category = "OpenID Connect",
    EnabledByDependencyOnly = true
)]

[assembly: Feature(
    Id = OpenIdConstants.Features.Client,
    Name = "OpenID Connect Client Integration",
    Description = "Allows authentication of users through an external OpenID Connect authorization server (also known as an identity provider).",
    Category = "OpenID Connect",
    Dependencies =
    [
        OpenIdConstants.Features.Core,
        "OrchardCore.Users.ExternalAuthentication",
    ]
)]

[assembly: Feature(
    Id = OpenIdConstants.Features.Management,
    Name = "OpenID Connect Management UI",
    Description = "Adds a user interface for managing OpenID Connect applications, scopes and permissions.",
    Category = "OpenID Connect",
    Dependencies =
    [
        OpenIdConstants.Features.Core,
    ]
)]

[assembly: Feature(
    Id = OpenIdConstants.Features.Server,
    Name = "OpenID Connect Authorization Server",
    Description = "Enables Orchard Core to function as an OpenID Connect authorization server/identity provider, supporting authentication and token issuance using OpenID Connect and OAuth 2.0 standards. To enable token validation, activate the 'OpenID Connect Token Validation' feature.",
    Category = "OpenID Connect",
    Dependencies =
    [
        OpenIdConstants.Features.Core,
        OpenIdConstants.Features.Management,
    ]
)]

[assembly: Feature(
    Id = OpenIdConstants.Features.Secrets,
    Name = "OpenID Connect Secrets",
    Description = "Allows storing OpenID Connect signing and encryption keys as secrets.",
    Dependencies =
    [
        OpenIdConstants.Features.Server,
        "OrchardCore.Secrets",
    ],
    Category = "OpenID Connect"
)]

[assembly: Feature(
    Id = OpenIdConstants.Features.Validation,
    Name = "OpenID Connect Token Validation",
    Description = "Validates tokens issued by the local OpenID Connect authorization server or other trusted servers supporting JWT and OpenID Connect discovery.",
    Category = "OpenID Connect",
    Dependencies =
    [
        OpenIdConstants.Features.Core,
    ]
)]

[assembly: FeatureVideo(OpenIdConstants.Features.Server, "OpenID Connect: Orchard Core as an Identity Provider", "https://www.youtube.com/watch?v=2LfHIp_oek4")]
[assembly: FeatureVideo(OpenIdConstants.Features.Server, "OpenID Connect Server: Flows, Endpoints and Keys", "https://www.youtube.com/watch?v=j2K9WDfZBNs")]
[assembly: FeatureVideo(OpenIdConstants.Features.Management, "OpenID Connect Applications and Scopes", "https://www.youtube.com/watch?v=Pk4EjS09Atg")]
[assembly: FeatureVideo(OpenIdConstants.Features.Client, "OpenID Connect Client: Sign In With Another Identity Provider", "https://www.youtube.com/watch?v=K1jIAxzrB3U")]
