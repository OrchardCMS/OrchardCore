using OrchardCore.Localization;

namespace OrchardCore.Jobs;

/// <summary>
/// The localized strings shared by the types of the Jobs module.
/// </summary>
internal static class JobsLocalizationSources
{
    /// <summary>
    /// The title of the card that holds the fields of a run.
    /// </summary>
    public static readonly LocalizationSource Run = LocalizationSource.Create("Run", typeof(JobsLocalizationSources));

    /// <summary>
    /// The title of the card that holds the job of a schedule.
    /// </summary>
    public static readonly LocalizationSource Job = LocalizationSource.Create("Job", typeof(JobsLocalizationSources));

    /// <summary>
    /// The title of the card that holds the occurrences of a schedule.
    /// </summary>
    public static readonly LocalizationSource Schedule = LocalizationSource.Create("Schedule", typeof(JobsLocalizationSources));
}
