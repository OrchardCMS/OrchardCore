using System.Collections.Concurrent;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.BackgroundTasks;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Jobs.Indexes;
using OrchardCore.Modules;
using OrchardCore.Settings;

namespace OrchardCore.Jobs.Services;

/// <summary>
/// Executes queued runs in the background, each in its own scope, detached from the request or background task that
/// queued it, so a long run neither delays a response nor blocks the background tasks. At most
/// <see cref="JobExecutionOptions.MaxConcurrentRuns"/> runs of each job of the tenant execute at once on this server,
/// so the long runs of a job don't hold up the runs of the others; the others wait for one to end, or are taken by
/// another server. Registered as a tenant singleton.
/// </summary>
public sealed class JobRunDispatcher
{
    // Above this delay a run is left to the background task, which starts it when it is due.
    private static readonly TimeSpan _maxDelay = TimeSpan.FromMinutes(2);

    // Limits the runs of all the tenants of this server, when configured: a tenant singleton can't hold it.
    private static SemaphoreSlim _serverSlots;
    private static readonly Lock _serverSlotsLock = new();

    private readonly IShellHost _shellHost;
    private readonly ShellSettings _shellSettings;
    private readonly JobRunTracker _tracker;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IClock _clock;
    private readonly ILogger _logger;
    private readonly int _maxConcurrentRuns;
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _slots = new(StringComparer.OrdinalIgnoreCase);
    private readonly int _maxConcurrentRunsPerServer;

    // The runs this server holds, with the name of their job.
    private readonly ConcurrentDictionary<string, string> _dispatched = new(StringComparer.Ordinal);

    public JobRunDispatcher(
        IShellHost shellHost,
        ShellSettings shellSettings,
        JobRunTracker tracker,
        IHttpContextAccessor httpContextAccessor,
        IClock clock,
        IOptions<JobExecutionOptions> options,
        ILogger<JobRunDispatcher> logger)
    {
        _shellHost = shellHost;
        _shellSettings = shellSettings;
        _tracker = tracker;
        _httpContextAccessor = httpContextAccessor;
        _clock = clock;
        _logger = logger;

        _maxConcurrentRuns = Math.Max(1, options.Value.MaxConcurrentRuns);
        _maxConcurrentRunsPerServer = options.Value.MaxConcurrentRunsPerServer;
    }

    /// <summary>
    /// Gets the number of runs that this server holds: the ones it executes, and the ones that wait for their due
    /// date or for a free slot.
    /// </summary>
    public int PendingCount => _dispatched.Count;

    /// <summary>
    /// Gets the number of runs of each job that this server holds, by the name of the job as the runs are indexed.
    /// </summary>
    /// <returns>The number of runs by job name. A job without any run on this server is not included.</returns>
    public IReadOnlyDictionary<string, int> GetPendingCounts()
    {
        return _dispatched.Values
            .CountBy(jobName => jobName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Starts a queued run in the background once it is due and fewer than
    /// <see cref="JobExecutionOptions.MaxConcurrentRuns"/> runs of its job execute, unless it already executes or
    /// waits on this server. It does nothing when another server took the run in between.
    /// </summary>
    /// <param name="runId">The run.</param>
    /// <param name="dueUtc">When the run is due, or <see langword="null"/> when it is due now.</param>
    /// <param name="jobName">The name of the job of the run, whose runs share the same slots.</param>
    /// <returns><see langword="true"/> when this server holds the run from now on, or <see langword="false"/> when it
    /// already did, or leaves it to the background task.</returns>
    public bool Dispatch(string runId, DateTime? dueUtc = null, string jobName = null)
    {
        if (string.IsNullOrEmpty(runId) || _tracker.Stopping.IsCancellationRequested)
        {
            return false;
        }

        var delay = dueUtc is null ? TimeSpan.Zero : dueUtc.Value - _clock.UtcNow;

        // The runs of a job wait for the runs of the same job, not for the ones of the others.
        jobName = JobRunIndexProvider.Truncate(jobName, JobRunIndex.MaxJobNameLength) ?? string.Empty;

        if (delay > _maxDelay || _tracker.IsRunning(runId) || !_dispatched.TryAdd(runId, jobName))
        {
            return false;
        }

        // Don't let the run inherit the shell scope and the HTTP context of the caller, which end before the run.
        using (ExecutionContext.SuppressFlow())
        {
            _ = Task.Run(() => ExecuteAsync(runId, delay, jobName));
        }

        return true;
    }

    private async Task ExecuteAsync(string runId, TimeSpan delay, string jobName)
    {
        var jobSlots = _slots.GetOrAdd(jobName, _ => new SemaphoreSlim(_maxConcurrentRuns, _maxConcurrentRuns));
        var acquired = false;
        SemaphoreSlim serverSlots = null;
        DateTime? retryUtc = null;

        try
        {
            if (delay > TimeSpan.Zero)
            {
                await Task.Delay(delay, _tracker.Stopping);
            }

            await jobSlots.WaitAsync(_tracker.Stopping);
            acquired = true;

            var slots = GetServerSlots();

            if (slots is not null)
            {
                await slots.WaitAsync(_tracker.Stopping);
                serverSlots = slots;
            }

            if (!_shellSettings.IsRunning())
            {
                return;
            }

            var shellScope = await _shellHost.GetScopeAsync(_shellSettings);

            await shellScope.UsingAsync(async scope =>
            {
                var httpContext = scope.ShellContext.CreateHttpContext();
                await SetBaseUrlAsync(scope, httpContext);
                _httpContextAccessor.HttpContext = httpContext;

                try
                {
                    retryUtc = await scope.ServiceProvider.GetRequiredService<JobRunExecutor>().ExecuteAsync(runId);
                }
                finally
                {
                    _httpContextAccessor.HttpContext = null;
                }
            });
        }
        catch (OperationCanceledException) when (_tracker.Stopping.IsCancellationRequested)
        {
            // The tenant is released; the run stays queued for another server, or for the next time it starts.
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "The job run '{RunId}' of the tenant '{TenantName}' couldn't be executed.", runId, _shellSettings.Name);
        }
        finally
        {
            serverSlots?.Release();

            if (acquired)
            {
                jobSlots.Release();
            }

            _dispatched.TryRemove(runId, out _);
        }

        if (retryUtc is not null)
        {
            // The next attempt of the run, on this server unless another one takes it first.
            Dispatch(runId, retryUtc, jobName);
        }
    }

    private SemaphoreSlim GetServerSlots()
    {
        if (_maxConcurrentRunsPerServer <= 0)
        {
            return null;
        }

        if (_serverSlots is null)
        {
            lock (_serverSlotsLock)
            {
                _serverSlots ??= new SemaphoreSlim(_maxConcurrentRunsPerServer, _maxConcurrentRunsPerServer);
            }
        }

        return _serverSlots;
    }

    private async Task SetBaseUrlAsync(ShellScope scope, HttpContext httpContext)
    {
        // Links a run creates, such as the links of an email, must point to the site, as when they come from a request.
        if (scope.ServiceProvider.GetService<ISiteService>() is not { } siteService)
        {
            return;
        }

        try
        {
            httpContext.SetBaseUrl((await siteService.GetSiteSettingsAsync()).BaseUrl);
        }
        catch (Exception ex) when (!ex.IsFatal())
        {
            _logger.LogError(ex, "Error while getting the base url from the site settings of the tenant '{TenantName}'.", _shellSettings.Name);
        }
    }
}
