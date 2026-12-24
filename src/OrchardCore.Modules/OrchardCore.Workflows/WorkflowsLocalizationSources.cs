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
    /// <summary>Gets the "All workflow types" text.</summary>
    public static readonly LocalizationSource AllWorkflowTypes = LocalizationSource.Create("All workflow types", typeof(WorkflowsLocalizationSources));

    /// <summary>The "Actions" label for the names of the actions defined by a workflow user task, not an item-action menu.</summary>
    public static readonly LocalizationSource UserTaskActions = LocalizationSource.Create("Actions", typeof(WorkflowsLocalizationSources),
        note: "Plural noun for the action names defined by a workflow user task, which determine its possible outcomes.");

    /// <summary>Gets the "Workflows" text.</summary>
    public static readonly LocalizationSource Workflows = LocalizationSource.Create("Workflows", typeof(WorkflowsLocalizationSources));

    /// <summary>Gets the title of the job that retries a workflow instance.</summary>
    public static readonly LocalizationSource RetryJobTitle = LocalizationSource.Create("Workflow retry", typeof(WorkflowsLocalizationSources));

    /// <summary>Gets the description of the job that retries a workflow instance.</summary>
    public static readonly LocalizationSource RetryJobDescription = LocalizationSource.Create("Retries the task of a workflow instance that faulted, when the delay of its retry policy is over.", typeof(WorkflowsLocalizationSources));

    /// <summary>Gets the title of the job that resumes a workflow instance that waits for a job run.</summary>
    public static readonly LocalizationSource ResumeJobTitle = LocalizationSource.Create("Workflow resumption", typeof(WorkflowsLocalizationSources));

    /// <summary>Gets the description of the job that resumes a workflow instance that waits for a job run.</summary>
    public static readonly LocalizationSource ResumeJobDescription = LocalizationSource.Create("Resumes a workflow instance that waits for a job run, when it couldn't be resumed as the run ended.", typeof(WorkflowsLocalizationSources));

    /// <summary>Gets the title of the job that runs a workflow.</summary>
    public static readonly LocalizationSource RunWorkflowJobTitle = LocalizationSource.Create("Run workflow", typeof(WorkflowsLocalizationSources));

    /// <summary>Gets the description of the job that runs a workflow.</summary>
    public static readonly LocalizationSource RunWorkflowJobDescription = LocalizationSource.Create("Starts an instance of a workflow. Its parameters are the WorkflowTypeId of the workflow, and optionally the Inputs of its input variables and a CorrelationId.", typeof(WorkflowsLocalizationSources));

    /// <summary>Gets the title of the job that triggers the timer events.</summary>
    public static readonly LocalizationSource TimerJobTitle = LocalizationSource.Create("Workflow timers", typeof(WorkflowsLocalizationSources));

    /// <summary>Gets the description of the job that triggers the timer events.</summary>
    public static readonly LocalizationSource TimerJobDescription = LocalizationSource.Create("Starts the workflows that begin with a timer event, and resumes the ones waiting on a timer that is due.", typeof(WorkflowsLocalizationSources));

    /// <summary>Gets the title of the trimming job.</summary>
    public static readonly LocalizationSource TrimmingJobTitle = LocalizationSource.Create("Workflow trimming", typeof(WorkflowsLocalizationSources));

    /// <summary>Gets the description of the trimming job.</summary>
    public static readonly LocalizationSource TrimmingJobDescription = LocalizationSource.Create("Deletes the workflow instances older than the retention period of the workflow trimming settings.", typeof(WorkflowsLocalizationSources));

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
