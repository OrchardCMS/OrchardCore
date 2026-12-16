using OrchardCore.Localization;

namespace OrchardCore.Lists;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Lists.ListsLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class ListsLocalizationSources
{
    /// <summary>The "Lists" card name.</summary>
    public static readonly LocalizationSource Lists = LocalizationSource.Create("Lists", typeof(ListsLocalizationSources),
        note: "Card name.");
}
