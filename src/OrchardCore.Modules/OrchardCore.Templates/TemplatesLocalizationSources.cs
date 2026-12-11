using OrchardCore.Localization;

namespace OrchardCore.Templates;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Templates.TemplatesLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class TemplatesLocalizationSources
{
    /// <summary>Gets the "All Admin Templates" text.</summary>
    public static readonly LocalizationSource AllAdminTemplates = LocalizationSource.Create("All Admin Templates", typeof(TemplatesLocalizationSources));

    /// <summary>Gets the "All Templates" text.</summary>
    public static readonly LocalizationSource AllTemplates = LocalizationSource.Create("All Templates", typeof(TemplatesLocalizationSources));

    /// <summary>The "Admin templates" card name.</summary>
    public static readonly LocalizationSource AdminTemplates = LocalizationSource.Create("Admin templates", typeof(TemplatesLocalizationSources),
        note: "Card name.");

    /// <summary>The "Templates" card name.</summary>
    public static readonly LocalizationSource Templates = LocalizationSource.Create("Templates", typeof(TemplatesLocalizationSources),
        note: "Card name.");

    /// <summary>The "Template" card name.</summary>
    public static readonly LocalizationSource Template = LocalizationSource.Create("Template", typeof(TemplatesLocalizationSources),
        note: "Card name.");
}
