using OrchardCore.Localization;

namespace OrchardCore.Forms;

/// <summary>Untranslated labels for form element options.</summary>
internal static class FormsLocalizationSources
{
    /// <summary>The "Search" name of the HTML search input type, not a command or category.</summary>
    public static readonly LocalizationSource SearchInputType = LocalizationSource.Create("Search", typeof(FormsLocalizationSources),
        note: "Name of the HTML search input type in a form element type selector; not a command or search category.");

    /// <summary>The "Visibility Settings" tab name, of the rules that show or hide a form element.</summary>
    public static readonly LocalizationSource VisibilitySettings = LocalizationSource.Create("Visibility Settings", typeof(FormsLocalizationSources),
        note: "Tab name, of the rules that show or hide a form element.");

    /// <summary>Options for rendering a form element's label.</summary>
    public static class LabelRendering
    {
        /// <summary>The "Standard" option for a normally visible label, rather than no label or a screen-reader-only label.</summary>
        public static readonly LocalizationSource Standard = LocalizationSource.Create("Standard", typeof(LabelRendering),
            note: "Option to show a regular visible form label; not a validation or content editor mode.");
    }

    /// <summary>Options for rendering a form element's validation messages.</summary>
    public static class ValidationRendering
    {
        /// <summary>The "Standard" option for displaying validation messages for a form element.</summary>
        public static readonly LocalizationSource Standard = LocalizationSource.Create("Standard", typeof(ValidationRendering),
            note: "Option to show validation messages for a form element; not a label or content editor mode.");
    }
}
