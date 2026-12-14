using OrchardCore.Localization;

namespace OrchardCore.OpenApi;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.OpenApi.OpenApiLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class OpenApiLocalizationSources
{
    /// <summary>The "Documentation UIs" card name.</summary>
    public static readonly LocalizationSource DocumentationUIs = LocalizationSource.Create("Documentation UIs", typeof(OpenApiLocalizationSources),
        note: "Card name.");

    /// <summary>The "Schema access" card name.</summary>
    public static readonly LocalizationSource SchemaAccess = LocalizationSource.Create("Schema access", typeof(OpenApiLocalizationSources),
        note: "Card name.");
}
