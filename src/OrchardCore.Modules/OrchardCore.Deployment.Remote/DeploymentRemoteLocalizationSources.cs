using OrchardCore.Localization;

namespace OrchardCore.Deployment.Remote;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Deployment.Remote.DeploymentRemoteLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class DeploymentRemoteLocalizationSources
{
    /// <summary>The "Credentials" card name.</summary>
    public static readonly LocalizationSource Credentials = LocalizationSource.Create("Credentials", typeof(DeploymentRemoteLocalizationSources),
        note: "Card name.");
}
