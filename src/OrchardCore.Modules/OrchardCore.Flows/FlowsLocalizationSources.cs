using OrchardCore.Localization;

namespace OrchardCore.Flows;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Flows.FlowsLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class FlowsLocalizationSources
{
    /// <summary>The "Editor" card name.</summary>
    public static readonly LocalizationSource Editor = LocalizationSource.Create("Editor", typeof(FlowsLocalizationSources),
        note: "Card name.");
}
