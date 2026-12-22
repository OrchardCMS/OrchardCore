using OrchardCore.Localization;

namespace OrchardCore.Integrations;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Integrations.IntegrationsLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class IntegrationsLocalizationSources
{
    /// <summary>The "Integrations" card name.</summary>
    public static readonly LocalizationSource Integrations = LocalizationSource.Create("Integrations", typeof(IntegrationsLocalizationSources),
        note: "Card name.");
}
