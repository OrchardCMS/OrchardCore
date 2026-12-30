using System.Diagnostics;
using OrchardCore.Environment.Shell;
using OrchardCore.Jobs.Indexes;
using OrchardCore.Jobs.Models;
using OrchardCore.Jobs.Services;
using OrchardCore.Tests.Apis.Context;
using YesSql;
using ISession = YesSql.ISession;

namespace OrchardCore.Tests.Modules.OrchardCore.Jobs;

public sealed class JobRunStoreTests
{
    // YesSql can share the result of a query with the identical ones that start before it ends. The end of a run was not recorded when
    // the server that executed it got the run as another scope had read it, before it was taken.
    [Fact]
    public async Task UpdateAsync_IdenticalQueryStartedBeforeTheLastChange_ReadsWhatIsCommitted()
    {
        // Arrange
        using var context = new SiteContext();
        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
            var features = (await featuresManager.GetAvailableFeaturesAsync()).Where(feature => feature.Id is "OrchardCore.Jobs");

            await featuresManager.EnableFeaturesAsync(features, force: true);
        });

        await context.WaitForDeferredTasksAsync(TestContext.Current.CancellationToken);

        var runId = Guid.NewGuid().ToString("n")[..26];

        await context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<ISession>().SaveAsync(new JobRun
        {
            RunId = runId,
            JobName = "NotRegistered",
            Status = JobRunStatus.Queued,
            CreatedUtc = DateTime.UtcNow,
            DueUtc = DateTime.UtcNow,
        }, collection: JobRun.Collection));

        // The first query of a scope is held once the database answered, and before its result is returned.
        var isHeld = new AsyncLocal<bool>();
        var hasRead = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var release = new ManualResetEventSlim();

        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "YesSql",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = _ =>
            {
                if (isHeld.Value && hasRead.TrySetResult())
                {
                    release.Wait(TimeSpan.FromSeconds(30));
                }
            },
        };

        ActivitySource.AddActivityListener(listener);

        var otherRead = Task.Run(() => context.UsingTenantScopeAsync(async scope =>
        {
            var session = scope.ServiceProvider.GetRequiredService<ISession>();
            isHeld.Value = true;

            await session.Query<JobRun, JobRunIndex>(index => index.RunId == runId, collection: JobRun.Collection)
                .FirstOrDefaultAsync(TestContext.Current.CancellationToken);
        }), TestContext.Current.CancellationToken);

        try
        {
            await hasRead.Task.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);

            await context.UsingTenantScopeAsync(async scope =>
            {
                var session = scope.ServiceProvider.GetRequiredService<ISession>();
                var run = Assert.Single(await session.Query<JobRun, JobRunIndex>(index => index.RunId == runId, collection: JobRun.Collection)
                    .ListAsync(TestContext.Current.CancellationToken));

                run.Status = JobRunStatus.Running;
                await session.SaveAsync(run, collection: JobRun.Collection);
            });

            // Act
            var outcome = JobRunUpdateOutcome.NotFound;

            var update = context.UsingTenantScopeAsync(async scope =>
            {
                (_, outcome) = await JobRunStore.UpdateAsync(runId, run =>
                {
                    if (run.Status != JobRunStatus.Running)
                    {
                        return false;
                    }

                    run.Status = JobRunStatus.Succeeded;

                    return true;
                });
            });

            // The update doesn't need the other read to end.
            await Task.WhenAny(update, Task.Delay(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
            release.Set();
            await update;

            // Assert
            Assert.Equal(JobRunUpdateOutcome.Saved, outcome);
        }
        finally
        {
            release.Set();
            await otherRead;
        }
    }
}
