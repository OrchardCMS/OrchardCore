using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Jobs;
using OrchardCore.Localization;
using OrchardCore.Mvc.ModelBinding;
using OrchardCore.Workflows.Display;
using OrchardCore.Workflows.Models;

namespace OrchardCore.Workflows.Jobs;

internal sealed class RunJobTaskDisplayDriver : ActivityDisplayDriver<RunJobTask, RunJobTaskViewModel>
{
    private readonly JobOptions _jobOptions;
    private readonly IAuthorizationService _authorizationService;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IStringLocalizerFactory _localizerFactory;

    internal readonly IStringLocalizer S;

    public RunJobTaskDisplayDriver(
        IOptions<JobOptions> jobOptions,
        IAuthorizationService authorizationService,
        IHttpContextAccessor httpContextAccessor,
        IStringLocalizerFactory localizerFactory,
        IStringLocalizer<RunJobTaskDisplayDriver> stringLocalizer)
    {
        _jobOptions = jobOptions.Value;
        _authorizationService = authorizationService;
        _httpContextAccessor = httpContextAccessor;
        _localizerFactory = localizerFactory;
        S = stringLocalizer;
    }

    protected override async ValueTask EditActivityAsync(RunJobTask activity, RunJobTaskViewModel model)
    {
        var jobs = new List<JobDescriptor>();

        // The job the task already runs stays in the list, so that saving the task doesn't change it.
        foreach (var job in _jobOptions.Jobs.Values.Where(job => job.CanRunManually))
        {
            if (string.Equals(job.Name, activity.JobName, StringComparison.OrdinalIgnoreCase) || await CanRunAsync(job))
            {
                jobs.Add(job);
            }
        }

        model.JobName = activity.JobName;
        model.RunTitle = activity.RunTitle.Expression;
        model.Parameters = activity.Parameters.Expression;
        model.WaitForCompletion = activity.WaitForCompletion;
        model.Jobs = JobActivityHelpers.ListJobs(jobs, _localizerFactory);
    }

    public override async Task<IDisplayResult> UpdateAsync(RunJobTask activity, UpdateEditorContext context)
    {
        var model = new RunJobTaskViewModel();

        await context.Updater.TryUpdateModelAsync(model, Prefix);

        var parameters = model.Parameters?.Trim();

        if (string.IsNullOrEmpty(model.JobName))
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(RunJobTaskViewModel.JobName), S["A job is required."]);
        }
        else if (_jobOptions.Find(model.JobName) is not { CanRunManually: true } job)
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(RunJobTaskViewModel.JobName), S["The job doesn't exist, such as when its feature is disabled, or can't be run from a workflow."]);
        }
        else if (ChangesWhatRuns(activity, model.JobName, parameters) && !await CanRunAsync(job))
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(RunJobTaskViewModel.JobName), S["You don't have the permission to run this job."]);
        }

        activity.JobName = model.JobName;
        activity.RunTitle = new WorkflowExpression<string>(model.RunTitle?.Trim());
        activity.Parameters = new WorkflowExpression<string>(parameters);
        activity.WaitForCompletion = model.WaitForCompletion;

        return await EditAsync(activity, context);
    }

    // A user who can't run the job can still edit and publish a workflow in which someone else picked it, as long as the
    // job and its parameters stay the same.
    private static bool ChangesWhatRuns(RunJobTask activity, string jobName, string parameters)
    {
        return !string.Equals(activity.JobName, jobName, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(Normalize(activity.Parameters?.Expression), Normalize(parameters), StringComparison.Ordinal);

        // A browser posts its own line endings, whatever the ones of the stored parameters, such as those of a recipe.
        static string Normalize(string value)
        {
            return (value ?? string.Empty).Trim().ReplaceLineEndings("\n");
        }
    }

    // A job that needs a permission to be run from the admin needs it to be run from a workflow as well.
    private async Task<bool> CanRunAsync(JobDescriptor job)
    {
        return job.Permission is null || await _authorizationService.AuthorizeAsync(_httpContextAccessor.HttpContext?.User, job.Permission);
    }
}

public class RunJobTaskViewModel
{
    public string JobName { get; set; }

    public string RunTitle { get; set; }

    public string Parameters { get; set; }

    public bool WaitForCompletion { get; set; }

    [BindNever]
    public List<(string Name, string Title)> Jobs { get; set; } = [];
}

internal sealed class JobRunCompletedEventDisplayDriver : ActivityDisplayDriver<JobRunCompletedEvent, JobRunCompletedEventViewModel>
{
    private readonly JobOptions _jobOptions;
    private readonly IStringLocalizerFactory _localizerFactory;

    public JobRunCompletedEventDisplayDriver(IOptions<JobOptions> jobOptions, IStringLocalizerFactory localizerFactory)
    {
        _jobOptions = jobOptions.Value;
        _localizerFactory = localizerFactory;
    }

    protected override void EditActivity(JobRunCompletedEvent activity, JobRunCompletedEventViewModel model)
    {
        model.JobName = activity.JobName;
        model.Status = activity.Status;
        model.Jobs = JobActivityHelpers.ListJobs(_jobOptions.Jobs.Values, _localizerFactory);
    }

    protected override void UpdateActivity(JobRunCompletedEventViewModel model, JobRunCompletedEvent activity)
    {
        activity.JobName = string.IsNullOrEmpty(model.JobName) ? null : model.JobName;
        activity.Status = string.IsNullOrEmpty(model.Status) ? null : model.Status;
    }
}

public class JobRunCompletedEventViewModel
{
    public string JobName { get; set; }

    public string Status { get; set; }

    [BindNever]
    public List<(string Name, string Title)> Jobs { get; set; } = [];
}

internal static class JobActivityHelpers
{
    // The jobs with their localized title, ordered by title.
    public static List<(string Name, string Title)> ListJobs(IEnumerable<JobDescriptor> jobs, IStringLocalizerFactory localizerFactory)
    {
        return jobs
            .Select(job => (job.Name, Title: job.Title is null ? job.Name : localizerFactory.Localize(job.Title).Value))
            .OrderBy(job => job.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }
}
