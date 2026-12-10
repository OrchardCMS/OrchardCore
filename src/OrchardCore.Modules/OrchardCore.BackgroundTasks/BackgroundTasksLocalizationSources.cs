using OrchardCore.Localization;

namespace OrchardCore.BackgroundTasks;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.BackgroundTasks.BackgroundTasksLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class BackgroundTasksLocalizationSources
{
    /// <summary>The "Properties" tab name.</summary>
    public static readonly LocalizationSource Properties = LocalizationSource.Create("Properties", typeof(BackgroundTasksLocalizationSources),
        note: "Tab name.");

    /// <summary>The "Advanced" tab name.</summary>
    public static readonly LocalizationSource Advanced = LocalizationSource.Create("Advanced", typeof(BackgroundTasksLocalizationSources),
        note: "Tab name.");

    /// <summary>The "Locking" card name.</summary>
    public static readonly LocalizationSource Locking = LocalizationSource.Create("Locking", typeof(BackgroundTasksLocalizationSources),
        note: "Card name.");
}
