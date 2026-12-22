using OrchardCore.Modules.Manifest;
using OrchardCore.OpenId;

[assembly: Module(
    Name = "OpenID Connect",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/users/openid-server/",
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Id = OpenIdConstants.Features.Core,
    Name = "OpenID Connect Core Services",
    Description = "Provides the foundational services for all OpenID Connect features.",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/settings/analytics-and-social/",
    Category = "OpenID Connect",
    EnabledByDependencyOnly = true
)]

[assembly: Feature(
    Id = OpenIdConstants.Features.Client,
    Name = "OpenID Connect Client Integration",
    Description = "Allows authentication of users through an external OpenID Connect authorization server (also known as an identity provider).",
    DocumentationUrl = ManifestConstants.OrchardCoreDocumentation + "user-manual/users/external-sign-in/",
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

[assembly: Feature(
    Id = "OrchardCore.OpenId.RemoteManagement",
    Name = "OpenID Connect Remote Management Configuration",
    Description = "Configures the OpenID Connect services required for remote management.",
    Category = "OpenID Connect",
    EnabledByDependencyOnly = true,
    Dependencies =
    [
        OpenIdConstants.Features.Management,
        OpenIdConstants.Features.Server,
        OpenIdConstants.Features.Validation,
    ]
)]

[assembly: Feature(
    Id = "OrchardCore.OpenId.RemoteManagement.Cli",
    Name = "OpenID Connect Remote Management CLI Configuration",
    Description = "Configures the Pomi native application and device authorization flow.",
    Category = "OpenID Connect",
    EnabledByDependencyOnly = true,
    Dependencies = ["OrchardCore.OpenId.RemoteManagement"]
)]

[assembly: Feature(
    Id = "OrchardCore.OpenId.RemoteManagement.Mcp",
    Name = "OpenID Connect Remote Management MCP Configuration",
    Description = "Configures OAuth applications for tenant MCP clients.",
    Category = "OpenID Connect",
    EnabledByDependencyOnly = true,
    Dependencies = ["OrchardCore.OpenId.RemoteManagement"]
)]
