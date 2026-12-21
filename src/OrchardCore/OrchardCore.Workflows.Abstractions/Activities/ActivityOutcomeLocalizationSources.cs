using OrchardCore.Localization;

namespace OrchardCore.Workflows.Activities;

/// <summary>
/// Untranslated outcomes shared by workflow activities across modules.
/// </summary>
public static class ActivityOutcomeLocalizationSources
{
    /// <summary>
    /// The "Done" outcome for a completed workflow activity, such as a loop, an email task or a form validation task.
    /// Completion does not necessarily mean validation succeeded.
    /// </summary>
    public static readonly LocalizationSource Done = LocalizationSource.Create("Done", typeof(ActivityOutcomeLocalizationSources),
        note: "Workflow activity completion outcome, for example after a loop, email task or form validation task. Completion does not necessarily mean validation succeeded.");
}
