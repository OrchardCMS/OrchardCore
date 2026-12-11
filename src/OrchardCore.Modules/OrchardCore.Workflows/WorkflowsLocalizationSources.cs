using OrchardCore.Localization;

namespace OrchardCore.Workflows;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Workflows.WorkflowsLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class WorkflowsLocalizationSources
{
    /// <summary>Gets the "All Workflow Types" text.</summary>
    public static readonly LocalizationSource AllWorkflowTypes = LocalizationSource.Create("All Workflow Types", typeof(WorkflowsLocalizationSources));

    /// <summary>The "Actions" label for the names of the actions defined by a workflow user task, not an item-action menu.</summary>
    public static readonly LocalizationSource UserTaskActions = LocalizationSource.Create("Actions", typeof(WorkflowsLocalizationSources),
        note: "Plural noun for the action names defined by a workflow user task, which determine its possible outcomes.");

    /// <summary>Gets the "Workflows" text.</summary>
    public static readonly LocalizationSource Workflows = LocalizationSource.Create("Workflows", typeof(WorkflowsLocalizationSources));

    /// <summary>The "Retry policy" card name.</summary>
    public static readonly LocalizationSource RetryPolicy = LocalizationSource.Create("Retry policy", typeof(WorkflowsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Execution" card name.</summary>
    public static readonly LocalizationSource Execution = LocalizationSource.Create("Execution", typeof(WorkflowsLocalizationSources),
        note: "Card name.");

    /// <summary>The "History" card name.</summary>
    public static readonly LocalizationSource History = LocalizationSource.Create("History", typeof(WorkflowsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Locking" card name.</summary>
    public static readonly LocalizationSource Locking = LocalizationSource.Create("Locking", typeof(WorkflowsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Retention" card name.</summary>
    public static readonly LocalizationSource Retention = LocalizationSource.Create("Retention", typeof(WorkflowsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Background task" card name.</summary>
    public static readonly LocalizationSource BackgroundTask = LocalizationSource.Create("Background task", typeof(WorkflowsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Properties" tab name, on the page cloning a workflow type.</summary>
    public static readonly LocalizationSource Properties = LocalizationSource.Create("Properties", typeof(WorkflowsLocalizationSources),
        note: "Tab name.");

    /// <summary>The "Advanced" tab name, on the page cloning a workflow type.</summary>
    public static readonly LocalizationSource Advanced = LocalizationSource.Create("Advanced", typeof(WorkflowsLocalizationSources),
        note: "Tab name.");
}
