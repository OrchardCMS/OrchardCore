using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NCrontab;
using NodaTime;
using OrchardCore.Entities;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Jobs.Indexes;
using OrchardCore.Jobs.Models;
using OrchardCore.Modules;
using OrchardCore.Settings;
using YesSql;
using IClock = OrchardCore.Modules.IClock;
using IIdGenerator = OrchardCore.Entities.IIdGenerator;
using ISession = YesSql.ISession;

namespace OrchardCore.Jobs.Services;

/// <summary>
/// Manages the schedules, and queues the runs of the ones that are due.
/// </summary>
public sealed class JobScheduleManager : IJobScheduleManager
{
    // The largest change of the clocks of a time zone, such as for daylight saving time, in hours.
    private const int MaxClockChangeHours = 3;

    private readonly ISession _session;
    private readonly IIdGenerator _idGenerator;
    private readonly IClock _clock;
    private readonly ISiteService _siteService;
    private readonly JobOptions _jobOptions;
    private readonly JobsState _state;
    private readonly ILogger _logger;
    private ITimeZone _siteTimeZone;

    public JobScheduleManager(
        ISession session,
        IIdGenerator idGenerator,
        IClock clock,
        ISiteService siteService,
        IOptions<JobOptions> jobOptions,
        JobsState state,
        ILogger<JobScheduleManager> logger)
    {
        _session = session;
        _idGenerator = idGenerator;
        _clock = clock;
        _siteService = siteService;
        _jobOptions = jobOptions.Value;
        _state = state;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<JobSchedule>> ListAsync()
    {
        var schedules = await EnsureDeclaredAsync();

        return schedules
            .OrderBy(schedule => schedule.JobName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(schedule => schedule.CreatedUtc)
            .ToList();
    }

    /// <inheritdoc />
    public async Task<JobSchedule> GetAsync(string scheduleId)
    {
        if (string.IsNullOrEmpty(scheduleId))
        {
            return null;
        }

        var id = JobRunIndexProvider.Truncate(scheduleId, JobRunIndex.MaxKeyLength);

        return await _session.Query<JobSchedule, JobScheduleIndex>(index => index.ScheduleId == id, collection: JobRun.Collection).FirstOrDefaultAsync();
    }

    /// <inheritdoc />
    public async Task SaveAsync(JobSchedule schedule)
    {
        ArgumentNullException.ThrowIfNull(schedule);

        // The schedule of a job that is not available anymore can be disabled.
        if (schedule.IsEnabled && _jobOptions.Find(schedule.JobName) is null)
        {
            throw new ArgumentException($"No job is registered with the name '{schedule.JobName}'.", nameof(schedule));
        }

        if (!IsValidCron(schedule.Cron))
        {
            throw new ArgumentException($"'{schedule.Cron}' is not a valid cron expression.", nameof(schedule));
        }

        if (!IsValidTimeZone(schedule.TimeZoneId))
        {
            throw new ArgumentException($"'{schedule.TimeZoneId}' is not a known time zone.", nameof(schedule));
        }

        if (string.IsNullOrWhiteSpace(schedule.TimeZoneId))
        {
            schedule.TimeZoneId = null;
        }

        var now = _clock.UtcNow;

        if (string.IsNullOrEmpty(schedule.ScheduleId))
        {
            schedule.ScheduleId = _idGenerator.GenerateUniqueId();
            schedule.CreatedUtc = now;
        }
        else
        {
            schedule.ModifiedUtc = now;
        }

        await SetNextOccurrenceAsync(schedule, now);

        await _session.SaveAsync(schedule, collection: JobRun.Collection);
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(string scheduleId)
    {
        var schedule = await GetAsync(scheduleId);

        // The schedule a registered job declares would be created again.
        if (schedule is null || (schedule.IsDeclared && _jobOptions.Find(schedule.JobName)?.Schedule is not null))
        {
            return false;
        }

        _session.Delete(schedule, collection: JobRun.Collection);

        return true;
    }

    /// <inheritdoc />
    public bool IsValidCron(string cron)
    {
        return !string.IsNullOrWhiteSpace(cron) && CrontabSchedule.TryParse(cron) is not null;
    }

    /// <inheritdoc />
    public bool IsValidTimeZone(string timeZoneId)
    {
        // The clock answers with the time zone of the server for an identifier it doesn't know.
        return string.IsNullOrWhiteSpace(timeZoneId)
            || string.Equals(_clock.GetTimeZone(timeZoneId).TimeZoneId, timeZoneId, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Gets the time zone a schedule applies to: its own when it has one, and the one of the site otherwise.
    /// </summary>
    /// <param name="timeZoneId">The identifier of the time zone of the schedule, if any.</param>
    /// <returns>The time zone.</returns>
    public async Task<ITimeZone> GetTimeZoneAsync(string timeZoneId)
    {
        if (!string.IsNullOrWhiteSpace(timeZoneId) && IsValidTimeZone(timeZoneId))
        {
            return _clock.GetTimeZone(timeZoneId);
        }

        return _siteTimeZone ??= _clock.GetTimeZone((await _siteService.GetSiteSettingsAsync()).TimeZoneId);
    }

    /// <summary>
    /// Gets the occurrence of a cron expression that follows a date, in UTC.
    /// </summary>
    /// <param name="cron">The cron expression.</param>
    /// <param name="timeZoneId">
    /// The identifier of the time zone the expression applies to. It applies to the time zone of the site when it
    /// is empty.
    /// </param>
    /// <param name="afterUtc">The date the occurrence follows, in UTC.</param>
    /// <returns>The occurrence, or <see langword="null"/> when the expression is not valid or never occurs.</returns>
    public async Task<DateTime?> GetNextOccurrenceAsync(string cron, string timeZoneId, DateTime afterUtc)
    {
        return GetNextOccurrence(cron, await GetTimeZoneAsync(timeZoneId), afterUtc);
    }

    private static DateTime? GetNextOccurrence(string cron, ITimeZone timeZone, DateTime afterUtc)
    {
        return GetNextOccurrence(cron, DateTimeZoneProviders.Tzdb.GetZoneOrNull(timeZone.TimeZoneId) ?? DateTimeZone.Utc, afterUtc);
    }

    /// <summary>
    /// Gets the occurrence of a cron expression that follows a date, in UTC, for an expression that applies to the
    /// local time of a time zone. A local time skipped when the clocks go forward occurs once they did, shifted by
    /// the length of the gap. A local time that occurs twice when the clocks go back occurs once, the first time,
    /// unless the expression also occurs an hour earlier, as one that occurs every minute or every hour, which keeps
    /// occurring while the clocks repeat the hour.
    /// </summary>
    /// <param name="cron">The cron expression.</param>
    /// <param name="zone">The time zone the expression applies to.</param>
    /// <param name="afterUtc">The date the occurrence follows, in UTC.</param>
    /// <returns>The occurrence, or <see langword="null"/> when the expression is not valid or never occurs.</returns>
    internal static DateTime? GetNextOccurrence(string cron, DateTimeZone zone, DateTime afterUtc)
    {
        var schedule = string.IsNullOrWhiteSpace(cron) ? null : CrontabSchedule.TryParse(cron);

        if (schedule is null)
        {
            return null;
        }

        var after = Instant.FromDateTimeUtc(DateTime.SpecifyKind(afterUtc, DateTimeKind.Utc));

        // The local times that follow the date can be earlier than its own local time, when the clocks go back: the
        // search starts a few hours before, which covers any change of the clocks, and keeps the first instant after
        // the date. The local times are found in order, and so are the first instants they denote.
        var localStart = after.InZone(zone).LocalDateTime.ToDateTimeUnspecified().AddHours(-MaxClockChangeHours);
        Instant? next = null;

        foreach (var localOccurrence in schedule.GetNextOccurrences(localStart, DateTime.MaxValue))
        {
            var local = LocalDateTime.FromDateTime(localOccurrence);
            var mapping = zone.MapLocal(local);

            // A local time skipped when the clocks go forward is shifted by the length of the gap.
            var first = mapping.Count == 0 ? local.InZoneLeniently(zone).ToInstant() : mapping.First().ToInstant();

            if (next is not null && first > next)
            {
                break;
            }

            var candidate = first > after || mapping.Count < 2 || !OccursAnHourEarlier(schedule, localOccurrence)
                ? first
                : mapping.Last().ToInstant();

            if (candidate > after && (next is null || candidate < next))
            {
                next = candidate;
            }
        }

        return next?.ToDateTimeUtc();

        static bool OccursAnHourEarlier(CrontabSchedule schedule, DateTime localOccurrence)
        {
            var earlier = localOccurrence.AddHours(-1);

            return schedule.GetNextOccurrence(earlier.AddMinutes(-1)) == earlier;
        }
    }

    private async Task SetNextOccurrenceAsync(JobSchedule schedule, DateTime afterUtc)
    {
        var timeZone = await GetTimeZoneAsync(schedule.TimeZoneId);

        schedule.NextOccurrenceUtc = GetNextOccurrence(schedule.Cron, timeZone, afterUtc);
        schedule.NextOccurrenceTimeZoneId = timeZone.TimeZoneId;
    }

    /// <summary>
    /// Computes again the next occurrence of the schedules whose time zone is not the one it was computed with,
    /// which happens to the schedules that follow the time zone of the site when it changes. Their next run would
    /// otherwise be queued at the time of the previous time zone. The schedules are only looked at when the time
    /// zone of the site is not the one this server last saw.
    /// </summary>
    /// <returns>A task that completes when the next occurrences are up to date.</returns>
    public async Task RefreshNextOccurrencesAsync()
    {
        var siteTimeZoneId = (await GetTimeZoneAsync(null)).TimeZoneId;

        if (string.Equals(_state.SiteTimeZoneId, siteTimeZoneId, StringComparison.Ordinal))
        {
            return;
        }

        var schedules = await _session.Query<JobSchedule, JobScheduleIndex>(collection: JobRun.Collection).ListAsync();
        var refreshed = true;

        foreach (var schedule in schedules)
        {
            if (await HasCurrentNextOccurrenceAsync(schedule))
            {
                continue;
            }

            var scheduleId = schedule.ScheduleId;

            try
            {
                await ShellScope.UsingChildScopeAsync(scope => scope.ServiceProvider.GetRequiredService<JobScheduleManager>().RefreshNextOccurrenceAsync(scheduleId));
            }
            catch (Exception ex) when (!ex.IsFatal())
            {
                _logger.LogError(ex, "The next occurrence of the job schedule '{ScheduleId}' couldn't be computed again.", scheduleId);
                refreshed = false;
            }
        }

        // A schedule that couldn't be refreshed is tried again the next time.
        if (refreshed)
        {
            _state.SiteTimeZoneId = siteTimeZoneId;
        }
    }

    private async Task<bool> HasCurrentNextOccurrenceAsync(JobSchedule schedule)
    {
        var timeZone = await GetTimeZoneAsync(schedule.TimeZoneId);

        return string.Equals(schedule.NextOccurrenceTimeZoneId, timeZone.TimeZoneId, StringComparison.Ordinal);
    }

    private async Task RefreshNextOccurrenceAsync(string scheduleId)
    {
        var schedule = await GetAsync(scheduleId);
        var now = _clock.UtcNow;

        // An occurrence that is already due creates its run, after which the next one is computed.
        if (schedule is null || await HasCurrentNextOccurrenceAsync(schedule) || schedule.NextOccurrenceUtc <= now)
        {
            return;
        }

        await SetNextOccurrenceAsync(schedule, now);
        await _session.SaveAsync(schedule, checkConcurrency: true, collection: JobRun.Collection);

        try
        {
            await _session.SaveChangesAsync();
        }
        catch (ConcurrencyException)
        {
            // Another server changed the schedule, and computed its next occurrence.
        }
    }

    /// <summary>
    /// Creates the schedules the registered jobs declare that don't exist yet, and deletes the ones that were
    /// created twice by servers starting at the same time.
    /// </summary>
    /// <returns>The schedules.</returns>
    public async Task<List<JobSchedule>> EnsureDeclaredAsync()
    {
        var schedules = (await _session.Query<JobSchedule, JobScheduleIndex>(collection: JobRun.Collection).ListAsync()).ToList();

        foreach (var duplicate in schedules.GroupBy(schedule => schedule.ScheduleId, StringComparer.OrdinalIgnoreCase).SelectMany(group => group.OrderBy(schedule => schedule.Id).Skip(1)).ToList())
        {
            _session.Delete(duplicate, collection: JobRun.Collection);
            schedules.Remove(duplicate);
        }

        var now = _clock.UtcNow;

        foreach (var descriptor in _jobOptions.Jobs.Values)
        {
            if (string.IsNullOrEmpty(descriptor.Schedule) || schedules.Any(schedule => string.Equals(schedule.ScheduleId, descriptor.Name, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var schedule = new JobSchedule
            {
                ScheduleId = descriptor.Name,
                JobName = descriptor.Name,
                Cron = descriptor.Schedule,
                IsEnabled = descriptor.ScheduleEnabled,
                IsDeclared = true,
                CreatedUtc = now,
            };

            await SetNextOccurrenceAsync(schedule, now);

            if (schedule.NextOccurrenceUtc is null)
            {
                _logger.LogError("The schedule '{Schedule}' the job '{JobName}' declares is not a valid cron expression.", descriptor.Schedule, descriptor.Name);
            }

            await _session.SaveAsync(schedule, collection: JobRun.Collection);
            schedules.Add(schedule);
        }

        return schedules;
    }

    /// <summary>
    /// Queues a run for each schedule that is due. Whatever the number of servers doing it at the same time, an
    /// occurrence creates a single run: the run is saved together with the next occurrence of its schedule, which
    /// only one server can change.
    /// </summary>
    /// <returns>A task that completes when the due schedules were processed.</returns>
    public async Task QueueDueAsync()
    {
        var now = _clock.UtcNow;

        var due = await _session
            .QueryIndex<JobScheduleIndex>(index => index.IsEnabled && index.NextOccurrenceUtc != null && index.NextOccurrenceUtc <= now, collection: JobRun.Collection)
            .ListAsync();

        foreach (var entry in due)
        {
            var scheduleId = entry.ScheduleId;

            try
            {
                await ShellScope.UsingChildScopeAsync(scope => scope.ServiceProvider.GetRequiredService<JobScheduleManager>().QueueOccurrenceAsync(scheduleId, now));
            }
            catch (Exception ex) when (!ex.IsFatal())
            {
                _logger.LogError(ex, "The run of the job schedule '{ScheduleId}' couldn't be queued.", scheduleId);
            }
        }
    }

    private async Task QueueOccurrenceAsync(string scheduleId, DateTime now)
    {
        var schedule = await GetAsync(scheduleId);

        if (schedule is null || !schedule.IsEnabled || schedule.NextOccurrenceUtc is null || schedule.NextOccurrenceUtc > now)
        {
            return;
        }

        // The occurrences missed while no server was running result in a single run.
        schedule.LastOccurrenceUtc = schedule.NextOccurrenceUtc;
        await SetNextOccurrenceAsync(schedule, now);

        if (_jobOptions.Find(schedule.JobName) is not null)
        {
            var jobManager = ShellScope.Services.GetRequiredService<IJobManager>();

            // While the run of an earlier occurrence didn't end, no other run is queued.
            var run = await jobManager.EnqueueAsync(schedule.JobName, schedule.Parameters, request =>
            {
                request.Title = schedule.Name;
                request.Trigger = JobTriggers.Schedule;
                request.ScheduleId = schedule.ScheduleId;
                request.DeduplicationKey = $"Schedule:{schedule.ScheduleId}";
            });

            schedule.LastRunId = run.RunId;
        }

        await _session.SaveAsync(schedule, checkConcurrency: true, collection: JobRun.Collection);

        try
        {
            await _session.SaveChangesAsync();
        }
        catch (ConcurrencyException)
        {
            // Another server queued the run of this occurrence: the run of this server was not saved.
        }
    }
}
