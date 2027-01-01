using OrchardCore.Localization;

namespace OrchardCore.OpenId;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.OpenId.OpenIdLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class OpenIdLocalizationSources
{
    /// <summary>Gets the "OpenID Connect" text.</summary>
    public static readonly LocalizationSource OpenIdConnect = LocalizationSource.Create("OpenID Connect", typeof(OpenIdLocalizationSources));

    /// <summary>Gets the title of the pruning job.</summary>
    public static readonly LocalizationSource PruningJobTitle = LocalizationSource.Create("OpenID tokens pruning", typeof(OpenIdLocalizationSources));

    /// <summary>Gets the description of the pruning job.</summary>
    public static readonly LocalizationSource PruningJobDescription = LocalizationSource.Create("Removes the tokens that are no longer valid, and the authorizations that have no valid token anymore.", typeof(OpenIdLocalizationSources));

    /// <summary>The "Flows" card name.</summary>
    public static readonly LocalizationSource Flows = LocalizationSource.Create("Flows", typeof(OpenIdLocalizationSources),
        note: "Card name.");

    /// <summary>The "Authorization" card name.</summary>
    public static readonly LocalizationSource Authorization = LocalizationSource.Create("Authorization", typeof(OpenIdLocalizationSources),
        note: "Card name.");

    /// <summary>The "Allowed scopes" card name.</summary>
    public static readonly LocalizationSource AllowedScopes = LocalizationSource.Create("Allowed scopes", typeof(OpenIdLocalizationSources),
        note: "Card name.");

    /// <summary>The "Client credentials roles" card name.</summary>
    public static readonly LocalizationSource ClientCredentialsRoles = LocalizationSource.Create("Client credentials roles", typeof(OpenIdLocalizationSources),
        note: "Card name.");

    /// <summary>The "Code flow" card name.</summary>
    public static readonly LocalizationSource CodeFlow = LocalizationSource.Create("Code flow", typeof(OpenIdLocalizationSources),
        note: "Card name.");

    /// <summary>The "Hybrid flow" card name.</summary>
    public static readonly LocalizationSource HybridFlow = LocalizationSource.Create("Hybrid flow", typeof(OpenIdLocalizationSources),
        note: "Card name.");

    /// <summary>The "Implicit flow" card name.</summary>
    public static readonly LocalizationSource ImplicitFlow = LocalizationSource.Create("Implicit flow", typeof(OpenIdLocalizationSources),
        note: "Card name.");

    /// <summary>The "Advanced" card name.</summary>
    public static readonly LocalizationSource Advanced = LocalizationSource.Create("Advanced", typeof(OpenIdLocalizationSources),
        note: "Card name.");

    /// <summary>The title of the deployment step exporting the client registrations.</summary>
    public static readonly LocalizationSource ClientRegistrations = LocalizationSource.Create("OpenID Connect authentication clients", typeof(OpenIdLocalizationSources),
        note: "Deployment step title.");

    /// <summary>The "Endpoints" card name.</summary>
    public static readonly LocalizationSource Endpoints = LocalizationSource.Create("Endpoints", typeof(OpenIdLocalizationSources),
        note: "Card name.");

    /// <summary>The "Client requirements" card name.</summary>
    public static readonly LocalizationSource ClientRequirements = LocalizationSource.Create("Client requirements", typeof(OpenIdLocalizationSources),
        note: "Card name.");

    /// <summary>The "Certificates" card name.</summary>
    public static readonly LocalizationSource Certificates = LocalizationSource.Create("Certificates", typeof(OpenIdLocalizationSources),
        note: "Card name.");

    /// <summary>The "Keys from secrets" card name.</summary>
    public static readonly LocalizationSource KeysFromSecrets = LocalizationSource.Create("Keys from secrets", typeof(OpenIdLocalizationSources),
        note: "Card name.");
}
