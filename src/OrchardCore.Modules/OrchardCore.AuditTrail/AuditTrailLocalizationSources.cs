using OrchardCore.Localization;

namespace OrchardCore.AuditTrail;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.AuditTrail.AuditTrailLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class AuditTrailLocalizationSources
{
    /// <summary>Gets the title of the trimming job.</summary>
    public static readonly LocalizationSource TrimmingJobTitle = LocalizationSource.Create("Audit trail trimming", typeof(AuditTrailLocalizationSources));

    /// <summary>Gets the description of the trimming job.</summary>
    public static readonly LocalizationSource TrimmingJobDescription = LocalizationSource.Create("Deletes the audit trail events older than the retention period of the audit trail settings.", typeof(AuditTrailLocalizationSources));

    /// <summary>The "Event info" card name.</summary>
    public static readonly LocalizationSource EventInfo = LocalizationSource.Create("Event info", typeof(AuditTrailLocalizationSources),
        note: "Card name.");

    /// <summary>The "Events" tab and card name.</summary>
    public static readonly LocalizationSource Events = LocalizationSource.Create("Events", typeof(AuditTrailLocalizationSources),
        note: "Tab and card name.");

    /// <summary>The "Privacy" card name.</summary>
    public static readonly LocalizationSource Privacy = LocalizationSource.Create("Privacy", typeof(AuditTrailLocalizationSources),
        note: "Card name.");

    /// <summary>The "Trimming" tab name.</summary>
    public static readonly LocalizationSource Trimming = LocalizationSource.Create("Trimming", typeof(AuditTrailLocalizationSources),
        note: "Tab name.");

    /// <summary>The "Trimming task" card name.</summary>
    public static readonly LocalizationSource TrimmingTask = LocalizationSource.Create("Trimming task", typeof(AuditTrailLocalizationSources),
        note: "Card name.");
}
