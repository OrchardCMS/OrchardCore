using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using OrchardCore.Admin;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Jobs.Models;
using OrchardCore.Jobs.Services;
using OrchardCore.Jobs.ViewModels;
using OrchardCore.Modules;
using OrchardCore.Settings;

namespace OrchardCore.Jobs.Controllers;

[Admin("Jobs/Schedules/{action}/{scheduleId?}", "JobSchedules{action}")]
public sealed class JobScheduleController : Controller
{
    private static readonly JsonSerializerOptions _indented = new() { WriteIndented = true };

    private readonly IAuthorizationService _authorizationService;
    private readonly IJobManager _jobManager;
    private readonly IJobScheduleManager _scheduleManager;
    private readonly JobDisplayService _displayService;
    private readonly ITimeZoneSelectListProvider _timeZoneSelectListProvider;
    private readonly ISiteService _siteService;
    private readonly IClock _clock;
    private readonly IDisplayManager<JobScheduleEditViewModel> _displayManager;
    private readonly IUpdateModelAccessor _updateModelAccessor;
    private readonly INotifier _notifier;

    internal readonly IStringLocalizer S;
    internal readonly IHtmlLocalizer H;

    public JobScheduleController(
        IAuthorizationService authorizationService,
        IJobManager jobManager,
        IJobScheduleManager scheduleManager,
        JobDisplayService displayService,
        ITimeZoneSelectListProvider timeZoneSelectListProvider,
        ISiteService siteService,
        IClock clock,
        IDisplayManager<JobScheduleEditViewModel> displayManager,
        IUpdateModelAccessor updateModelAccessor,
        INotifier notifier,
        IStringLocalizer<JobScheduleController> stringLocalizer,
        IHtmlLocalizer<JobScheduleController> htmlLocalizer)
    {
        _authorizationService = authorizationService;
        _jobManager = jobManager;
        _scheduleManager = scheduleManager;
        _displayService = displayService;
        _timeZoneSelectListProvider = timeZoneSelectListProvider;
        _siteService = siteService;
        _clock = clock;
        _displayManager = displayManager;
        _updateModelAccessor = updateModelAccessor;
        _notifier = notifier;
        S = stringLocalizer;
        H = htmlLocalizer;
    }

    [Admin("Jobs/Schedules", "JobSchedules")]
    public async Task<IActionResult> Index()
    {
        if (!await _authorizationService.AuthorizeAsync(User, JobsPermissions.ViewJobs))
        {
            return Forbid();
        }

        var canManage = await _authorizationService.AuthorizeAsync(User, JobsPermissions.ManageJobs);

        var model = new JobScheduleIndexViewModel
        {
            CanCreate = canManage && (await GetSchedulableJobsAsync()).Count > 0,

            // The AdminList shape renders the schedules with the configured layout (List, Grid, ...).
            List = new AdminListContext<JobSchedule>
            {
                Source = await _scheduleManager.ListAsync(),
                ShowSelectAll = false,
            },
        };

        return View(model);
    }

    public async Task<IActionResult> Create(string jobName)
    {
        if (!await _authorizationService.AuthorizeAsync(User, JobsPermissions.ManageJobs))
        {
            return Forbid();
        }

        // The job may ask for a permission of its own to be run or scheduled.
        if (!await _authorizationService.CanManageJobAsync(User, _displayService.Find(jobName)))
        {
            return Forbid();
        }

        var model = new JobScheduleEditViewModel { IsNew = true, JobName = jobName, Cron = "0 0 * * *" };

        await PopulateAsync(model, null);
        model.Editor = await _displayManager.BuildEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: true);

        return View(nameof(Edit), model);
    }

    [HttpPost, ActionName(nameof(Create))]
    public async Task<IActionResult> CreatePOST(JobScheduleEditViewModel model)
    {
        if (!await _authorizationService.AuthorizeAsync(User, JobsPermissions.ManageJobs))
        {
            return Forbid();
        }

        model.IsNew = true;

        await PopulateAsync(model, null);
        model.Editor = await _displayManager.UpdateEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: true);

        var job = _displayService.Find(model.JobName);

        if (!string.IsNullOrEmpty(model.JobName) && (job is null || !job.CanRunManually))
        {
            ModelState.AddModelError(nameof(JobScheduleEditViewModel.JobName), S["The job can't be scheduled."]);
        }

        if (job is not null && !await _authorizationService.CanRunJobAsync(User, job))
        {
            return Forbid();
        }

        var parameters = Validate(model);

        if (!ModelState.IsValid)
        {
            return View(nameof(Edit), model);
        }

        await _scheduleManager.SaveAsync(new JobSchedule
        {
            JobName = job.Name,
            Name = string.IsNullOrWhiteSpace(model.Name) ? null : model.Name.Trim(),
            Cron = model.Cron.Trim(),
            TimeZoneId = string.IsNullOrWhiteSpace(model.TimeZoneId) ? null : model.TimeZoneId,
            IsEnabled = model.IsEnabled,
            Parameters = parameters,
        });

        await _notifier.SuccessAsync(H["The schedule was created."]);

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(string scheduleId)
    {
        if (!await _authorizationService.AuthorizeAsync(User, JobsPermissions.ManageJobs))
        {
            return Forbid();
        }

        var schedule = await _scheduleManager.GetAsync(scheduleId);

        if (schedule is null)
        {
            return NotFound();
        }

        // The job may ask for a permission of its own to be run or scheduled.
        if (!await _authorizationService.CanManageJobAsync(User, _displayService.Find(schedule.JobName)))
        {
            return Forbid();
        }

        var model = new JobScheduleEditViewModel
        {
            ScheduleId = schedule.ScheduleId,
            JobName = schedule.JobName,
            Name = schedule.Name,
            Cron = schedule.Cron,
            TimeZoneId = schedule.TimeZoneId,
            IsEnabled = schedule.IsEnabled,
            Parameters = schedule.Parameters?.ToJsonString(_indented),
        };

        await PopulateAsync(model, schedule);
        model.Editor = await _displayManager.BuildEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: false);

        return View(model);
    }

    [HttpPost, ActionName(nameof(Edit))]
    public async Task<IActionResult> EditPOST(string scheduleId, JobScheduleEditViewModel model)
    {
        if (!await _authorizationService.AuthorizeAsync(User, JobsPermissions.ManageJobs))
        {
            return Forbid();
        }

        var schedule = await _scheduleManager.GetAsync(scheduleId);

        if (schedule is null)
        {
            return NotFound();
        }

        // The job may ask for a permission of its own to be run or scheduled.
        if (!await _authorizationService.CanManageJobAsync(User, _displayService.Find(schedule.JobName)))
        {
            return Forbid();
        }

        // The job of a schedule doesn't change.
        model.ScheduleId = schedule.ScheduleId;
        model.JobName = schedule.JobName;

        await PopulateAsync(model, schedule);
        model.Editor = await _displayManager.UpdateEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: false);
        ModelState.Remove(nameof(JobScheduleEditViewModel.JobName));

        if (_displayService.Find(schedule.JobName) is null)
        {
            ModelState.AddModelError(string.Empty, S["The job of this schedule is not available anymore, such as when its feature is disabled."]);
        }

        var parameters = Validate(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        schedule.Name = string.IsNullOrWhiteSpace(model.Name) ? null : model.Name.Trim();
        schedule.Cron = model.Cron.Trim();
        schedule.TimeZoneId = string.IsNullOrWhiteSpace(model.TimeZoneId) ? null : model.TimeZoneId;
        schedule.IsEnabled = model.IsEnabled;
        schedule.Parameters = parameters;

        await _scheduleManager.SaveAsync(schedule);
        await _notifier.SuccessAsync(H["The schedule was saved."]);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Enable(string scheduleId)
    {
        return await SetEnabledAsync(scheduleId, true);
    }

    [HttpPost]
    public async Task<IActionResult> Disable(string scheduleId)
    {
        return await SetEnabledAsync(scheduleId, false);
    }

    /// <summary>
    /// Queues a run of the job of a schedule, with its parameters, without changing its next occurrence.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Run(string scheduleId)
    {
        if (!await _authorizationService.AuthorizeAsync(User, JobsPermissions.ManageJobs))
        {
            return Forbid();
        }

        var schedule = await _scheduleManager.GetAsync(scheduleId);

        if (schedule is null)
        {
            return NotFound();
        }

        // The job may ask for a permission of its own to be run or scheduled.
        if (!await _authorizationService.CanManageJobAsync(User, _displayService.Find(schedule.JobName)))
        {
            return Forbid();
        }

        if (_displayService.Find(schedule.JobName) is null)
        {
            await _notifier.WarningAsync(H["The job of this schedule is not available anymore, such as when its feature is disabled."]);

            return RedirectToAction(nameof(Index));
        }

        var run = await _jobManager.EnqueueAsync(schedule.JobName, schedule.Parameters, request =>
        {
            request.Title = schedule.Name;
            request.Trigger = JobTriggers.Manual;
            request.TriggeredBy = User.Identity?.Name;
            request.ScheduleId = schedule.ScheduleId;
        });

        await _notifier.SuccessAsync(H["A run of the job was queued. <a href=\"{0}\">View the run</a>.", Url.Action(nameof(JobRunController.Details), "JobRun", new { runId = run.RunId })]);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(string scheduleId)
    {
        if (!await _authorizationService.AuthorizeAsync(User, JobsPermissions.ManageJobs))
        {
            return Forbid();
        }

        // The job may ask for a permission of its own to be run or scheduled.
        if (await _scheduleManager.GetAsync(scheduleId) is { } schedule && !await _authorizationService.CanManageJobAsync(User, _displayService.Find(schedule.JobName)))
        {
            return Forbid();
        }

        if (await _scheduleManager.DeleteAsync(scheduleId))
        {
            await _notifier.SuccessAsync(H["The schedule was deleted."]);
        }
        else
        {
            await _notifier.WarningAsync(H["The schedule can't be deleted, as its job declares it. Use 'Disable' instead."]);
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> SetEnabledAsync(string scheduleId, bool enabled)
    {
        if (!await _authorizationService.AuthorizeAsync(User, JobsPermissions.ManageJobs))
        {
            return Forbid();
        }

        var schedule = await _scheduleManager.GetAsync(scheduleId);

        if (schedule is null)
        {
            return NotFound();
        }

        // The job may ask for a permission of its own to be run or scheduled.
        if (!await _authorizationService.CanManageJobAsync(User, _displayService.Find(schedule.JobName)))
        {
            return Forbid();
        }

        // The schedule of a job that is not available can still be disabled.
        if (enabled && _displayService.Find(schedule.JobName) is null)
        {
            await _notifier.WarningAsync(H["The job of this schedule is not available anymore, such as when its feature is disabled."]);

            return RedirectToAction(nameof(Index));
        }

        schedule.IsEnabled = enabled;
        await _scheduleManager.SaveAsync(schedule);

        await _notifier.SuccessAsync(enabled ? H["The schedule was enabled."] : H["The schedule was disabled."]);

        return RedirectToAction(nameof(Index));
    }

    private JsonObject Validate(JobScheduleEditViewModel model)
    {
        if (!string.IsNullOrWhiteSpace(model.Cron) && !_scheduleManager.IsValidCron(model.Cron.Trim()))
        {
            ModelState.AddModelError(nameof(JobScheduleEditViewModel.Cron), S["The schedule is not a valid cron expression with five fields."]);
        }

        if (!_scheduleManager.IsValidTimeZone(model.TimeZoneId))
        {
            ModelState.AddModelError(nameof(JobScheduleEditViewModel.TimeZoneId), S["The time zone is not a known one."]);
        }

        JsonObject parameters = null;

        if (!string.IsNullOrWhiteSpace(model.Parameters) && !JobController.TryParseParameters(model.Parameters, out parameters))
        {
            ModelState.AddModelError(nameof(JobScheduleEditViewModel.Parameters), S["The parameters must be a JSON object, such as {0}.", "{ \"name\": \"value\" }"]);
        }

        return parameters;
    }

    private async Task PopulateAsync(JobScheduleEditViewModel model, JobSchedule schedule)
    {
        // The first choice follows the time zone of the site, and tells which one it is at the moment. The same
        // time zone can be selected among the others, to keep the schedule in it when the one of the site changes.
        var siteTimeZone = _clock.GetTimeZone((await _siteService.GetSiteSettingsAsync()).TimeZoneId);

        model.TimeZones = [new SelectListItem(S["Time zone of the site, currently {0}", siteTimeZone.TimeZoneId], string.Empty)];
        model.TimeZones.AddRange((await _timeZoneSelectListProvider.GetTimeZoneSelectListAsync(HttpContext.RequestAborted))
            .Select(timeZone => new SelectListItem(timeZone.Value, timeZone.Key)));

        model.IsDeclared = schedule?.IsDeclared == true;
        model.DefaultCron = model.IsDeclared ? _displayService.Find(schedule.JobName)?.Schedule : null;

        model.Jobs = schedule is not null
            ? [new SelectListItem(_displayService.GetTitle(schedule.JobName), schedule.JobName)]
            : await GetSchedulableJobsAsync();
    }

    // The jobs that can be run from the admin, and that the user may run.
    private async Task<List<SelectListItem>> GetSchedulableJobsAsync()
    {
        var jobs = new List<SelectListItem>();

        foreach (var job in _displayService.GetJobs())
        {
            if (job.CanRunManually && await _authorizationService.CanRunJobAsync(User, job))
            {
                jobs.Add(new SelectListItem(_displayService.GetTitle(job), job.Name));
            }
        }

        return jobs;
    }
}
