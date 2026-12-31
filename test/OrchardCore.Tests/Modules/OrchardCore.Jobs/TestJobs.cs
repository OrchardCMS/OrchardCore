using OrchardCore.Jobs;
using OrchardCore.Jobs.Models;
using OrchardCore.Security.Permissions;
using ISession = YesSql.ISession;

namespace OrchardCore.Tests.Modules.OrchardCore.Jobs;

/// <summary>
/// What a run of <see cref="TestJob"/> does. Each test uses a key of its own, to read what its runs did.
/// </summary>
public sealed class TestJobParameters
{
    public string Key { get; set; }

    /// <summary>
    /// Gets or sets the number of executions that fail before one succeeds.
    /// </summary>
    public int FailCount { get; set; }

    public int DelayMilliseconds { get; set; }

    public bool WaitForCancellation { get; set; }

    public int Children { get; set; }

    public int FailingChildren { get; set; }

    /// <summary>
    /// Gets or sets when the child runs are recorded as succeeded as soon as they are queued, without executing, such
    /// as by a server whose clock is ahead.
    /// </summary>
    public DateTime? ChildrenEndUtc { get; set; }

    /// <summary>
    /// Gets or sets the number of executions that fail once their child runs, which then wait to be canceled, are saved.
    /// </summary>
    public int FailAfterChildrenCount { get; set; }
}

public sealed class TestJobState
{
    public int Executions;
    public int Concurrent;
    public int MaxConcurrent;
    public int Canceled;

    /// <summary>
    /// The name of the user the last execution saw as the current one.
    /// </summary>
    public string UserName;
}

/// <summary>
/// Records the name of the user the handlers of the end of the runs see as the current one, by run.
/// </summary>
public sealed class TestJobRunHandler : IJobRunHandler
{
    public static readonly ConcurrentDictionary<string, string> UserNames = new(StringComparer.Ordinal);

    private readonly IHttpContextAccessor _httpContextAccessor;

    public TestJobRunHandler(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Task CompletedAsync(JobRun run)
    {
        UserNames[run.RunId] = _httpContextAccessor.HttpContext?.User?.Identity?.Name ?? string.Empty;

        return Task.CompletedTask;
    }
}

/// <summary>
/// A job for the tests of the jobs engine, registered for every tenant of the test site. It counts its executions
/// by key, and fails, waits or queues child runs as its parameters say.
/// </summary>
public sealed class TestJob : IJob
{
    public const string Name = "TestJob";

    public const string DeclaredScheduleName = "TestDeclaredScheduleJob";

    public const string TransientName = "TestTransientJob";

    public const string ManualName = "TestManualJob";

    public const string TransientManualName = "TestTransientManualJob";

    public const string RestrictedName = "TestRestrictedJob";

    public static readonly Permission RestrictedPermission = new("RunTestRestrictedJob");

    public static readonly ConcurrentDictionary<string, TestJobState> States = new(StringComparer.Ordinal);

    public static TestJobState GetState(string key) => States.GetOrAdd(key, _ => new TestJobState());

    public async Task ExecuteAsync(JobExecutionContext context, CancellationToken cancellationToken)
    {
        var parameters = context.GetParameters<TestJobParameters>();
        var state = GetState(parameters.Key);
        state.UserName = context.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext?.User?.Identity?.Name ?? string.Empty;
        var executions = Interlocked.Increment(ref state.Executions);
        var concurrent = Interlocked.Increment(ref state.Concurrent);

        int max;
        while (concurrent > (max = Volatile.Read(ref state.MaxConcurrent)))
        {
            Interlocked.CompareExchange(ref state.MaxConcurrent, concurrent, max);
        }

        try
        {
            context.LogInformation($"Execution {executions}");
            context.ReportProgress(50, "Half way");

            if (parameters.DelayMilliseconds > 0)
            {
                await Task.Delay(parameters.DelayMilliseconds, cancellationToken);
            }

            if (parameters.WaitForCancellation)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            if (executions <= parameters.FailCount)
            {
                throw new InvalidOperationException($"Test failure {executions}");
            }

            var failsAfterChildren = executions <= parameters.FailAfterChildrenCount;

            for (var i = 0; i < parameters.Children; i++)
            {
                await context.EnqueueChildAsync(Name, new TestJobParameters
                {
                    Key = $"{parameters.Key}/{i}",
                    FailCount = i < parameters.FailingChildren ? 1 : 0,
                    WaitForCancellation = failsAfterChildren,
                }, request =>
                {
                    if (parameters.ChildrenEndUtc is { } endUtc)
                    {
                        request.Alter = run =>
                        {
                            run.Status = JobRunStatus.Succeeded;
                            run.CompletedUtc = endUtc;
                        };
                    }
                });
            }

            if (failsAfterChildren)
            {
                await context.ServiceProvider.GetRequiredService<ISession>().SaveChangesAsync(cancellationToken);

                throw new InvalidOperationException($"Test failure {executions}, after its child runs were queued");
            }

            context.SetResult(new TestJobResult { Executions = executions });
        }
        catch (OperationCanceledException)
        {
            Interlocked.Increment(ref state.Canceled);

            throw;
        }
        finally
        {
            Interlocked.Decrement(ref state.Concurrent);
        }
    }
}

public sealed class TestJobResult
{
    public int Executions { get; set; }
}
