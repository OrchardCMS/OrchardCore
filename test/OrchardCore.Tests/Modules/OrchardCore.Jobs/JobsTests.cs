using System.Diagnostics;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Hosting;
using OrchardCore.Environment.Shell;
using OrchardCore.Jobs;
using OrchardCore.Jobs.BackgroundTasks;
using OrchardCore.Jobs.Indexes;
using OrchardCore.Jobs.Models;
using OrchardCore.Jobs.Services;
using OrchardCore.Modules;
using OrchardCore.Settings;
using OrchardCore.Tests.Apis.Context;
using OrchardCore.Tests.Modules.OrchardCore.DataPipelines;
using OrchardCore.Users;
using OrchardCore.Users.Models;
using YesSql;
using ISession = YesSql.ISession;

namespace OrchardCore.Tests.Modules.OrchardCore.Jobs;

public sealed class JobsTests
{
    [Fact]
    public async Task Enqueue_RegisteredJob_RunsOnceAndRecordsTheRun()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var key = NewKey();

        // Act
        var runId = await EnqueueAsync(context, new TestJobParameters { Key = key }, request => request.Title = "A title");
        var run = await WaitForRunAsync(context, runId);

        // Assert
        Assert.True(run.Status == JobRunStatus.Succeeded, run.Error);
        Assert.Equal(1, TestJob.GetState(key).Executions);
        Assert.Equal(TestJob.Name, run.JobName);
        Assert.Equal("A title", run.Title);
        Assert.Equal(JobTriggers.Code, run.Trigger);
        Assert.Equal(1, run.Attempt);
        Assert.Equal(100, run.Progress);
        Assert.NotNull(run.StartedUtc);
        Assert.NotNull(run.CompletedUtc);
        Assert.NotNull(run.DurationMilliseconds);
        Assert.Equal(TimeSpan.FromMilliseconds(run.DurationMilliseconds.Value), run.GetDuration());
        Assert.False(string.IsNullOrEmpty(run.NodeId));
        Assert.Contains(run.Log, entry => entry.Message == "Execution 1");
        Assert.Equal(1, run.Result?["Executions"]?.GetValue<int>());
    }

    [Fact]
    public async Task Enqueue_UnknownJob_Throws()
    {
        // Arrange
        using var context = await CreateContextAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var manager = scope.ServiceProvider.GetRequiredService<IJobManager>();

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => manager.EnqueueAsync("NotAJob"));
        });
    }

    [Fact]
    public async Task Enqueue_FailingJob_FailsWithItsError()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var key = NewKey();

        // Act
        var runId = await EnqueueAsync(context, new TestJobParameters { Key = key, FailCount = 1 });
        var run = await WaitForRunAsync(context, runId);

        // Assert
        Assert.Equal(JobRunStatus.Failed, run.Status);
        Assert.Equal("Test failure 1", run.Error);
        Assert.Contains(nameof(InvalidOperationException), run.ErrorDetails, StringComparison.Ordinal);
        Assert.Equal(1, TestJob.GetState(key).Executions);
    }

    [Fact]
    public async Task Enqueue_FailingJobWithAttemptsLeft_RunsAgainAndSucceeds()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var key = NewKey();

        // Act
        var runId = await EnqueueAsync(context, new TestJobParameters { Key = key, FailCount = 2 }, request => request.MaxAttempts = 3);
        var run = await WaitForRunAsync(context, runId);

        // Assert
        Assert.True(run.Status == JobRunStatus.Succeeded, run.Error);
        Assert.Equal(3, run.Attempt);
        Assert.Equal(3, TestJob.GetState(key).Executions);
        Assert.Null(run.Error);
        Assert.Contains(run.Log, entry => entry.Message.StartsWith("Attempt 1 of 3 failed", StringComparison.Ordinal));
        Assert.Contains(run.Log, entry => entry.Message.StartsWith("Attempt 2 of 3 failed", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Enqueue_SameDeduplicationKey_ReturnsTheActiveRun()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var key = NewKey();
        var due = DateTime.UtcNow.AddHours(1);

        // Act
        var first = await EnqueueAsync(context, new TestJobParameters { Key = key }, request =>
        {
            request.DeduplicationKey = key;
            request.DueUtc = due;
        });
        var second = await EnqueueAsync(context, new TestJobParameters { Key = key }, request =>
        {
            request.DeduplicationKey = key;
            request.DueUtc = due;
        });

        // Assert
        Assert.Equal(first, second);
        Assert.Equal(1, await CountRunsAsync(context, index => index.DeduplicationKey == key));
    }

    [Fact]
    public async Task Enqueue_ReplaceQueued_ReschedulesTheRun()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var key = NewKey();

        var first = await EnqueueAsync(context, new TestJobParameters { Key = key, FailCount = 1 }, request =>
        {
            request.DeduplicationKey = key;
            request.DueUtc = DateTime.UtcNow.AddHours(1);
        });

        // Act
        var second = await EnqueueAsync(context, new TestJobParameters { Key = key }, request =>
        {
            request.DeduplicationKey = key;
            request.ReplaceQueued = true;
        });
        var run = await WaitForRunAsync(context, second);

        // Assert
        Assert.Equal(first, second);
        Assert.True(run.Status == JobRunStatus.Succeeded, run.Error);
        Assert.Equal(1, TestJob.GetState(key).Executions);
    }

    [Fact]
    public async Task Enqueue_DueLater_StartsWhenDue()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var key = NewKey();
        var due = DateTime.UtcNow.AddSeconds(3);

        // Act
        var runId = await EnqueueAsync(context, new TestJobParameters { Key = key }, request => request.DueUtc = due);
        var queued = await GetRunAsync(context, runId);
        var run = await WaitForRunAsync(context, runId);

        // Assert
        Assert.Equal(JobRunStatus.Queued, queued.Status);
        Assert.True(run.Status == JobRunStatus.Succeeded, run.Error);
        Assert.True(run.StartedUtc >= due.AddSeconds(-1.5), $"Started {run.StartedUtc:O}, due {due:O}.");
    }

    [Fact]
    public async Task Cancel_ScheduledRun_CancelsItAtOnce()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var key = NewKey();
        var runId = await EnqueueAsync(context, new TestJobParameters { Key = key }, request => request.DueUtc = DateTime.UtcNow.AddHours(1));

        // Act
        var canceled = false;
        await context.UsingTenantScopeAsync(async scope => canceled = await scope.ServiceProvider.GetRequiredService<IJobManager>().CancelAsync(runId, "a test"));
        var run = await GetRunAsync(context, runId);

        // Assert
        Assert.True(canceled);
        Assert.Equal(JobRunStatus.Canceled, run.Status);
        Assert.NotNull(run.CompletedUtc);
        Assert.Equal(0, TestJob.GetState(key).Executions);
        Assert.Contains(run.Log, entry => entry.Message.Contains("a test", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Cancel_RunningRun_StopsIt()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var key = NewKey();
        var runId = await EnqueueAsync(context, new TestJobParameters { Key = key, WaitForCancellation = true });
        await WaitForRunAsync(context, runId, run => run.Status == JobRunStatus.Running && TestJob.GetState(key).Executions == 1);

        // Act
        await context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<IJobManager>().CancelAsync(runId));
        var run = await WaitForRunAsync(context, runId);

        // Assert
        Assert.Equal(JobRunStatus.Canceled, run.Status);
        Assert.Equal(1, TestJob.GetState(key).Canceled);
    }

    [Fact]
    public async Task Execute_SeveralServersAtOnce_RunsOnce()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var key = NewKey();
        var runId = await CreateRunAsync(context, new TestJobParameters { Key = key, DelayMilliseconds = 200 });

        // Act: each scope stands for a server that found the queued run.
        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() =>
            context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<JobRunExecutor>().ExecuteAsync(runId)))));
        var run = await WaitForRunAsync(context, runId);

        // Assert
        Assert.True(run.Status == JobRunStatus.Succeeded, run.Error);
        Assert.Equal(1, run.Attempt);
        Assert.Equal(1, TestJob.GetState(key).Executions);
    }

    [Fact]
    public async Task Execute_RunsQueuedAtOnceWithTheSameDeduplicationKey_ExecutesOne()
    {
        // Arrange: servers that queue the same work at the same time don't see the run of the others, so each of
        // them saved one.
        using var context = await CreateContextAsync();
        var key = NewKey();
        var runIds = new List<string>();

        for (var i = 0; i < 3; i++)
        {
            runIds.Add(await CreateRunAsync(context, new TestJobParameters { Key = key, DelayMilliseconds = 2_000 }, run => run.DeduplicationKey = key));
        }

        // Act: several servers each try to execute every run at the same time.
        await Task.WhenAll(runIds.SelectMany(runId => Enumerable.Range(0, 2).Select(_ => Task.Run(() =>
            context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<JobRunExecutor>().ExecuteAsync(runId))))));

        // Assert: a single run did the work, and the others are removed as if they had not been queued.
        var remaining = new List<JobRun>();

        foreach (var runId in runIds)
        {
            if (await GetRunAsync(context, runId) is { } run)
            {
                remaining.Add(run);
            }
        }

        var executed = Assert.Single(remaining);
        Assert.True(executed.Status == JobRunStatus.Succeeded, executed.Error);
        Assert.Equal(1, TestJob.GetState(key).Executions);
    }

    [Fact]
    public async Task Execute_DuplicateRunsTakenWhileTheFirstOneEnds_NeverRemovesARunThatExecuted()
    {
        // Arrange: the runs don't last, so the first one ends while the servers check whether the others are duplicates.
        using var context = await CreateContextAsync();

        for (var i = 0; i < 15; i++)
        {
            var key = NewKey();
            var runIds = new List<string>();

            for (var j = 0; j < 3; j++)
            {
                runIds.Add(await CreateRunAsync(context, new TestJobParameters { Key = key }, run => run.DeduplicationKey = key));
            }

            // Act: several servers each try to execute every run at the same time.
            var executions = Task.WhenAll(runIds.SelectMany(runId => Enumerable.Range(0, 4).Select(_ => Task.Run(() =>
                context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<JobRunExecutor>().ExecuteAsync(runId))))));

            // Assert: a duplicate is removed at once, so nobody sees it as a run that ended without executing.
            do
            {
                Assert.Equal(0, await CountRunsAsync(context, index => index.DeduplicationKey == key && index.Status == nameof(JobRunStatus.Canceled)));
            }
            while (!executions.IsCompleted);

            await executions;

            // A run that a server takes once the first one ended executes, and is then kept.
            var succeeded = 0;

            foreach (var runId in runIds)
            {
                if (await GetRunAsync(context, runId) is { Status: JobRunStatus.Succeeded })
                {
                    succeeded++;
                }
            }

            Assert.InRange(succeeded, 1, runIds.Count);
            Assert.Equal(succeeded, TestJob.GetState(key).Executions);
        }
    }

    [Fact]
    public async Task Enqueue_CancelInProgressWhileARunWithTheKeyExecutes_ReplacesIt()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var key = NewKey();
        var concurrencyKey = NewKey();
        var runningId = await EnqueueAsync(context, new TestJobParameters { Key = key, WaitForCancellation = true }, request => request.ConcurrencyKey = concurrencyKey);
        await WaitForRunAsync(context, runningId, run => run.Status == JobRunStatus.Running && TestJob.GetState(key).Executions == 1);

        // Act
        var newKey = NewKey();
        var newId = await EnqueueAsync(context, new TestJobParameters { Key = newKey }, request =>
        {
            request.ConcurrencyKey = concurrencyKey;
            request.CancelInProgress = true;
        });

        var replaced = await WaitForRunAsync(context, runningId);
        var replacing = await WaitForRunAsync(context, newId, dispatch: true);

        // Assert: the run that executed stopped, and the new one started once it ended.
        Assert.Equal(JobRunStatus.Canceled, replaced.Status);
        Assert.True(replaced.Superseded);
        Assert.Contains("superseded", replaced.Error, StringComparison.Ordinal);
        Assert.Equal(1, TestJob.GetState(key).Canceled);

        Assert.True(replacing.Status == JobRunStatus.Succeeded, replacing.Error);
        Assert.False(replacing.Superseded);
        Assert.True(replacing.StartedUtc >= replaced.CompletedUtc);
        Assert.Equal(1, TestJob.GetState(newKey).Executions);
    }

    [Fact]
    public async Task Enqueue_CancelInProgress_CancelsTheRunsWithTheKeyThatDidNotStart()
    {
        // Arrange: a run that is due later, and a run with another key.
        using var context = await CreateContextAsync();
        var key = NewKey();
        var concurrencyKey = NewKey();

        var laterId = await EnqueueAsync(context, new TestJobParameters { Key = key }, request =>
        {
            request.ConcurrencyKey = concurrencyKey;
            request.DueUtc = DateTime.UtcNow.AddHours(1);
        });

        var otherId = await EnqueueAsync(context, new TestJobParameters { Key = key }, request =>
        {
            request.ConcurrencyKey = NewKey();
            request.DueUtc = DateTime.UtcNow.AddHours(1);
        });

        // Act
        var newId = await EnqueueAsync(context, new TestJobParameters { Key = key }, request =>
        {
            request.ConcurrencyKey = concurrencyKey;
            request.CancelInProgress = true;
        });

        var replacing = await WaitForRunAsync(context, newId);
        var replaced = await WaitForRunAsync(context, laterId);

        // Assert
        Assert.True(replacing.Status == JobRunStatus.Succeeded, replacing.Error);
        Assert.Equal(JobRunStatus.Canceled, replaced.Status);
        Assert.True(replaced.Superseded);
        Assert.Equal(1, TestJob.GetState(key).Executions);

        // The runs with another key are not its concern.
        Assert.Equal(JobRunStatus.Queued, (await GetRunAsync(context, otherId)).Status);
    }

    [Fact]
    public async Task Enqueue_CancelInProgressWithoutAConcurrencyKey_Throws()
    {
        // Arrange
        using var context = await CreateContextAsync();

        // Act & Assert
        await context.UsingTenantScopeAsync(async scope =>
        {
            var manager = scope.ServiceProvider.GetRequiredService<IJobManager>();

            await Assert.ThrowsAsync<InvalidOperationException>(() => manager.EnqueueAsync<TestJob>(new TestJobParameters { Key = NewKey() }, request => request.CancelInProgress = true));
        });
    }

    [Fact]
    public async Task Execute_RunsThatCancelInProgressQueuedAtOnce_ExecutesTheMostRecent()
    {
        // Arrange: servers that queue runs at the same time don't see the run of the others.
        using var context = await CreateContextAsync();
        var key = NewKey();
        var concurrencyKey = NewKey();
        var now = DateTime.UtcNow;
        var runIds = new List<string>();

        for (var i = 3; i >= 1; i--)
        {
            var created = now.AddSeconds(-i);

            runIds.Add(await CreateRunAsync(context, new TestJobParameters { Key = key, DelayMilliseconds = 200 }, run =>
            {
                run.ConcurrencyKey = concurrencyKey;
                run.CancelInProgress = true;
                run.CreatedUtc = created;
            }));
        }

        // Act: several servers each try to execute every run at the same time.
        await Task.WhenAll(runIds.SelectMany(runId => Enumerable.Range(0, 2).Select(_ => Task.Run(() =>
            context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<JobRunExecutor>().ExecuteAsync(runId))))));

        // Assert: whichever server looked at whichever run first, the most recent one does the work.
        var mostRecent = await WaitForRunAsync(context, runIds[^1], dispatch: true);
        Assert.True(mostRecent.Status == JobRunStatus.Succeeded, mostRecent.Error);

        foreach (var runId in runIds[..^1])
        {
            var replaced = await WaitForRunAsync(context, runId);

            Assert.Equal(JobRunStatus.Canceled, replaced.Status);
            Assert.True(replaced.Superseded);
        }

        Assert.Equal(1, TestJob.GetState(key).Executions);
    }

    [Fact]
    public async Task BackgroundTask_AbandonedRunThatWasAskedToStop_IsCanceledAndNotRunAgain()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var key = NewKey();
        var runId = await CreateRunAsync(context, new TestJobParameters { Key = key }, run =>
        {
            run.Status = JobRunStatus.Running;
            run.NodeId = "another-server";
            run.Attempt = 1;
            run.MaxAttempts = 2;
            run.CancellationRequested = true;
            run.StartedUtc = DateTime.UtcNow.AddHours(-2);
            run.HeartbeatUtc = DateTime.UtcNow.AddHours(-1);
        });

        // Act
        await context.UsingTenantScopeAsync(scope => new JobsBackgroundTask().DoWorkAsync(scope.ServiceProvider, CancellationToken.None));
        var run = await WaitForRunAsync(context, runId);

        // Assert
        Assert.Equal(JobRunStatus.Canceled, run.Status);
        Assert.Equal(1, run.Attempt);
        Assert.Equal(0, TestJob.GetState(key).Executions);
    }

    [Fact]
    public async Task Delete_RunWhoseChildRunsQueuedRuns_DeletesThemAll()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var completed = DateTime.UtcNow;

        var parentId = await CreateRunAsync(context, new TestJobParameters { Key = NewKey() }, run => Complete(run, null));
        var childId = await CreateRunAsync(context, new TestJobParameters { Key = NewKey() }, run => Complete(run, parentId));
        var grandchildId = await CreateRunAsync(context, new TestJobParameters { Key = NewKey() }, run => Complete(run, childId));
        var otherId = await CreateRunAsync(context, new TestJobParameters { Key = NewKey() }, run => Complete(run, null));

        // Act
        var deleted = false;
        await context.UsingTenantScopeAsync(async scope => deleted = await scope.ServiceProvider.GetRequiredService<IJobManager>().DeleteAsync(parentId));

        // Assert
        Assert.True(deleted);
        Assert.Null(await GetRunAsync(context, parentId));
        Assert.Null(await GetRunAsync(context, childId));
        Assert.Null(await GetRunAsync(context, grandchildId));
        Assert.NotNull(await GetRunAsync(context, otherId));

        void Complete(JobRun run, string parentRunId)
        {
            run.Status = JobRunStatus.Succeeded;
            run.CompletedUtc = completed;
            run.ParentRunId = parentRunId;
        }
    }

    [Fact]
    public async Task Execute_SameConcurrencyKey_RunsOneAtATime()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var key = NewKey();
        var runIds = new List<string>();

        for (var i = 0; i < 4; i++)
        {
            runIds.Add(await CreateRunAsync(context, new TestJobParameters { Key = key, DelayMilliseconds = 300 }, run => run.ConcurrencyKey = key));
        }

        // Act: several servers each try to execute every run at the same time.
        await Task.WhenAll(runIds.SelectMany(runId => Enumerable.Range(0, 2).Select(_ => Task.Run(() =>
            context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<JobRunExecutor>().ExecuteAsync(runId))))));

        foreach (var runId in runIds)
        {
            // The runs that waited are started as the others end.
            var run = await WaitForRunAsync(context, runId, dispatch: true);
            Assert.True(run.Status == JobRunStatus.Succeeded, run.Error);
        }

        // Assert
        var state = TestJob.GetState(key);
        Assert.Equal(4, state.Executions);
        Assert.Equal(1, state.MaxConcurrent);
    }

    [Fact]
    public async Task Enqueue_JobWithChildren_WaitsForThemAndSucceeds()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var key = NewKey();

        // Act
        var runId = await EnqueueAsync(context, new TestJobParameters { Key = key, Children = 3 });
        var run = await WaitForRunAsync(context, runId);

        // Assert
        Assert.True(run.Status == JobRunStatus.Succeeded, run.Error);

        IReadOnlyList<JobRun> children = [];
        await context.UsingTenantScopeAsync(async scope => children = await scope.ServiceProvider.GetRequiredService<IJobManager>().ListChildrenAsync(runId));

        Assert.Equal(3, children.Count);
        Assert.All(children, child =>
        {
            Assert.Equal(JobRunStatus.Succeeded, child.Status);
            Assert.Equal(JobTriggers.Parent, child.Trigger);
            Assert.True(child.CompletedUtc <= run.CompletedUtc);
        });
    }

    [Fact]
    public async Task Execute_ChildRunsEndedAfterTheClockOfTheRun_EndsNoEarlierThanThem()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var childrenEndUtc = DateTime.UtcNow.AddHours(1);

        // Act: the child runs already ended when the run that queued them ends.
        var runId = await EnqueueAsync(context, new TestJobParameters { Key = NewKey(), Children = 2, ChildrenEndUtc = childrenEndUtc });
        var run = await WaitForRunAsync(context, runId);

        // Assert
        Assert.True(run.Status == JobRunStatus.Succeeded, run.Error);

        var children = await ListChildrenAsync(context, runId);

        Assert.Equal(2, children.Count);
        Assert.All(children, child => Assert.True(child.CompletedUtc <= run.CompletedUtc));
    }

    [Theory]
    [InlineData(JobRunStatus.Succeeded, JobRunStatus.Succeeded)]
    [InlineData(JobRunStatus.Failed, JobRunStatus.Failed)]
    public async Task TryCompleteParent_ChildRunsEndedAfterTheClockOfTheParent_EndsNoEarlierThanThem(JobRunStatus childStatus, JobRunStatus expectedStatus)
    {
        // Arrange
        using var context = await CreateContextAsync();
        var lastChildEndUtc = DateTime.UtcNow.AddHours(1);
        var runId = await CreateRunAsync(context, new TestJobParameters { Key = NewKey() }, run =>
        {
            run.Status = JobRunStatus.Waiting;
            run.Attempt = 1;
        });

        foreach (var childEndUtc in new[] { lastChildEndUtc.AddMinutes(-1), lastChildEndUtc })
        {
            await CreateRunAsync(context, new TestJobParameters { Key = NewKey() }, run =>
            {
                run.Status = childStatus;
                run.ParentRunId = runId;
                run.ParentAttempt = 1;
                run.CompletedUtc = childEndUtc;
            });
        }

        // Act
        await context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<JobRunCoordinator>().TryCompleteParentAsync(runId));
        var run = await GetRunAsync(context, runId);

        // Assert
        Assert.Equal(expectedStatus, run.Status);

        var children = await ListChildrenAsync(context, runId);

        Assert.Equal(2, children.Count);
        Assert.All(children, child => Assert.True(child.CompletedUtc <= run.CompletedUtc));
    }

    [Fact]
    public async Task Enqueue_JobWithFailingChild_Fails()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var key = NewKey();

        // Act
        var runId = await EnqueueAsync(context, new TestJobParameters { Key = key, Children = 3, FailingChildren = 1 });
        var run = await WaitForRunAsync(context, runId);

        // Assert
        Assert.Equal(JobRunStatus.Failed, run.Status);
        Assert.Equal("1 of its 3 child runs didn't succeed.", run.Error);
    }

    [Fact]
    public async Task Execute_AttemptThatFailsAfterQueuingChildren_CancelsThemAndIgnoresThem()
    {
        // Arrange
        using var context = await CreateContextAsync();

        // Act: the child runs of the first attempt never end on their own.
        var runId = await EnqueueAsync(context, new TestJobParameters { Key = NewKey(), Children = 2, FailAfterChildrenCount = 1 }, request => request.MaxAttempts = 2);
        var run = await WaitForRunAsync(context, runId);

        // Assert
        Assert.True(run.Status == JobRunStatus.Succeeded, run.Error);
        Assert.Equal(2, run.Attempt);

        var children = await ListChildrenAsync(context, runId);

        Assert.Equal(4, children.Count);
        Assert.Equal(2, children.Count(child => child.ParentAttempt == 1));

        foreach (var child in children)
        {
            var ended = await WaitForRunAsync(context, child.RunId);

            Assert.Equal(child.ParentAttempt == 1 ? JobRunStatus.Canceled : JobRunStatus.Succeeded, ended.Status);
        }
    }

    [Fact]
    public async Task Execute_LastAttemptThatFailsAfterQueuingChildren_CancelsThem()
    {
        // Arrange
        using var context = await CreateContextAsync();

        // Act
        var runId = await EnqueueAsync(context, new TestJobParameters { Key = NewKey(), Children = 2, FailAfterChildrenCount = 1 });
        var run = await WaitForRunAsync(context, runId);

        // Assert
        Assert.Equal(JobRunStatus.Failed, run.Status);

        var children = await ListChildrenAsync(context, runId);

        Assert.Equal(2, children.Count);

        foreach (var child in children)
        {
            Assert.Equal(JobRunStatus.Canceled, (await WaitForRunAsync(context, child.RunId)).Status);
        }
    }

    [Fact]
    public async Task EnqueueChild_RunThatExecutesAsAUser_ExecutesAsTheSameUser()
    {
        // Arrange
        using var context = await CreateContextAsync();
        const string userId = "the-user";

        // Act
        var runId = await EnqueueAsync(context, new TestJobParameters { Key = NewKey(), Children = 1 }, request => request.Alter = run => run.RunAsUserId = userId);
        var run = await WaitForRunAsync(context, runId);

        // Assert
        Assert.True(run.Status == JobRunStatus.Succeeded, run.Error);
        Assert.Equal(userId, Assert.Single(await ListChildrenAsync(context, runId)).RunAsUserId);
    }

    [Fact]
    public async Task EnqueueChild_SameDeduplicationKeyAsAChildOfAPreviousAttempt_QueuesItsOwn()
    {
        // Arrange: the child run of the first attempt of a run still executes on another server.
        using var context = await CreateContextAsync();
        var key = NewKey();
        const string parentRunId = "the-parent";

        var previousId = await CreateRunAsync(context, new TestJobParameters { Key = NewKey() }, run =>
        {
            run.Status = JobRunStatus.Running;
            run.NodeId = "another-server";
            run.HeartbeatUtc = DateTime.UtcNow;
            run.DeduplicationKey = key;
            run.ParentRunId = parentRunId;
            run.ParentAttempt = 1;
        });

        // Act
        var sameAttemptId = await EnqueueAsync(context, new TestJobParameters { Key = NewKey() }, request => Configure(request, attempt: 1));
        var nextAttemptId = await EnqueueAsync(context, new TestJobParameters { Key = NewKey() }, request => Configure(request, attempt: 2));

        // Assert
        Assert.Equal(previousId, sameAttemptId);
        Assert.NotEqual(previousId, nextAttemptId);

        // The server that takes the run doesn't remove it as a duplicate either.
        var run = await WaitForRunAsync(context, nextAttemptId);
        Assert.True(run.Status == JobRunStatus.Succeeded, run.Error);

        void Configure(JobRequest request, int attempt)
        {
            request.DeduplicationKey = key;
            request.ParentRunId = parentRunId;
            request.ParentAttempt = attempt;
        }
    }

    [Fact]
    public async Task Execute_RunThatExecutesAsAUser_OnlyExecutesItsJobAsTheUser()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var key = NewKey();
        var user = await CreateUserAsync(context, isEnabled: true);

        // Act
        var runId = await EnqueueAsync(context, new TestJobParameters { Key = key }, request => request.Alter = run => run.RunAsUserId = user.UserId);
        await WaitForRunAsync(context, runId);

        // Assert
        Assert.Equal(user.UserName, TestJob.GetState(key).UserName);
        Assert.Equal(string.Empty, await WaitForHandlerAsync(runId));
    }

    [Fact]
    public async Task Execute_RunThatExecutesAsADisabledUser_ExecutesWithoutAUser()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var key = NewKey();
        var user = await CreateUserAsync(context, isEnabled: false);

        // Act
        var runId = await EnqueueAsync(context, new TestJobParameters { Key = key }, request => request.Alter = run => run.RunAsUserId = user.UserId);
        var run = await WaitForRunAsync(context, runId);

        // Assert
        Assert.True(run.Status == JobRunStatus.Succeeded, run.Error);
        Assert.Equal(string.Empty, TestJob.GetState(key).UserName);
        Assert.Contains(run.Log, entry => entry.Message.Contains("executes without a user", StringComparison.Ordinal));
    }

    [Fact]
    public void Stopping_TrackerThatIsDisposed_IsCanceled()
    {
        // Arrange
        var lifetime = new Mock<IHostApplicationLifetime>();
        var tracker = new JobRunTracker(lifetime.Object);
        var stopping = tracker.Stopping;

        // Act
        tracker.Dispose();

        // Assert: the runs that still wait on the server read the token after the tenant is released.
        Assert.True(stopping.IsCancellationRequested);
        Assert.True(tracker.Stopping.IsCancellationRequested);
    }

    [Fact]
    public async Task Enqueue_LongKeysThatDifferByTheirEnd_QueuesARunForEach()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var prefix = NewKey() + new string('k', JobRunIndex.MaxKeyLength);
        var due = DateTime.UtcNow.AddHours(1);

        // Act
        var first = await EnqueueAsync(context, new TestJobParameters { Key = NewKey() }, request => Configure(request, prefix + "1"));
        var second = await EnqueueAsync(context, new TestJobParameters { Key = NewKey() }, request => Configure(request, prefix + "2"));
        var again = await EnqueueAsync(context, new TestJobParameters { Key = NewKey() }, request => Configure(request, prefix + "1"));

        // Assert
        Assert.NotEqual(first, second);
        Assert.Equal(first, again);

        void Configure(JobRequest request, string key)
        {
            request.DeduplicationKey = key;
            request.DueUtc = due;
        }
    }

    [Fact]
    public async Task Enqueue_ReplaceQueuedInAScopeThatFails_LeavesTheRunAsItIs()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var key = NewKey();

        var runId = await EnqueueAsync(context, new TestJobParameters { Key = key }, request =>
        {
            request.Title = "First";
            request.DeduplicationKey = key;
            request.DueUtc = DateTime.UtcNow.AddHours(1);
        });

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(() => context.UsingTenantScopeAsync(async scope =>
        {
            await scope.ServiceProvider.GetRequiredService<IJobManager>().EnqueueAsync<TestJob>(new TestJobParameters { Key = key }, request =>
            {
                request.Title = "Second";
                request.DeduplicationKey = key;
                request.ReplaceQueued = true;
            });

            throw new InvalidOperationException("The request failed.");
        }));

        await Task.Delay(500, TestContext.Current.CancellationToken);
        var run = await GetRunAsync(context, runId);

        // Assert
        Assert.Equal(JobRunStatus.Queued, run.Status);
        Assert.Equal("First", run.Title);
        Assert.Equal(0, TestJob.GetState(key).Executions);
    }

    [Fact]
    public async Task BackgroundTask_ManyRunsOfAJobWaitForASlot_StartsTheRunsOfTheOtherJobs()
    {
        // Arrange: more runs of a job than the background task looks at, which hold all the slots of the job.
        using var context = await CreateContextAsync();
        var key = NewKey();
        var due = DateTime.UtcNow.AddMinutes(-10);

        await context.UsingTenantScopeAsync(async scope =>
        {
            var session = scope.ServiceProvider.GetRequiredService<ISession>();

            for (var i = 0; i < 60; i++)
            {
                await session.SaveAsync(NewRun(TestJob.Name, new TestJobParameters { Key = key, WaitForCancellation = true }, due), collection: JobRun.Collection);
            }
        });

        await RunBackgroundTaskAsync();

        var other = NewRun(TestJob.ManualName, new TestJobParameters { Key = NewKey() }, due.AddMinutes(5));
        await context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<ISession>().SaveAsync(other, collection: JobRun.Collection));

        // Act
        await RunBackgroundTaskAsync();
        var run = await WaitForRunAsync(context, other.RunId);

        // Assert
        Assert.True(run.Status == JobRunStatus.Succeeded, run.Error);

        // Don't leave the runs executing after the test.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var jobName = TestJob.Name;
            var jobManager = scope.ServiceProvider.GetRequiredService<IJobManager>();

            foreach (var index in await scope.ServiceProvider.GetRequiredService<ISession>().QueryIndex<JobRunIndex>(index => index.JobName == jobName, collection: JobRun.Collection).ListAsync())
            {
                await jobManager.CancelAsync(index.RunId);
            }
        });

        Task RunBackgroundTaskAsync()
            => context.UsingTenantScopeAsync(scope => new JobsBackgroundTask().DoWorkAsync(scope.ServiceProvider, CancellationToken.None));

        static JobRun NewRun(string jobName, TestJobParameters parameters, DateTime dueUtc) => new()
        {
            RunId = Guid.NewGuid().ToString("n")[..26],
            JobName = jobName,
            Status = JobRunStatus.Queued,
            Trigger = JobTriggers.Code,
            Parameters = JObject.FromObject(parameters),
            CreatedUtc = dueUtc,
            DueUtc = dueUtc,
        };
    }

    [Fact]
    public async Task BackgroundTask_ManyHeldRunsOfSeveralJobs_StartsTheRunsBehindThem()
    {
        // Arrange: this server holds more runs than the background task starts, of jobs that each hold fewer.
        using var context = await CreateContextAsync();
        var due = DateTime.UtcNow.AddMinutes(-10);
        var blocked = new List<string>();

        for (var i = 0; i < 60; i++)
        {
            blocked.Add(await CreateRunAsync(context, new TestJobParameters { Key = NewKey(), WaitForCancellation = true }, run =>
            {
                run.JobName = blocked.Count % 2 == 0 ? TestJob.Name : TestJob.ManualName;
                run.DueUtc = due;
            }));
        }

        await context.UsingTenantScopeAsync(scope =>
        {
            var dispatcher = scope.ServiceProvider.GetRequiredService<JobRunDispatcher>();

            for (var i = 0; i < blocked.Count; i++)
            {
                dispatcher.Dispatch(blocked[i], jobName: i % 2 == 0 ? TestJob.Name : TestJob.ManualName);
            }

            return Task.CompletedTask;
        });

        var otherId = await CreateRunAsync(context, new TestJobParameters { Key = NewKey() }, run =>
        {
            run.JobName = TestJob.RestrictedName;
            run.DueUtc = due.AddMinutes(5);
        });

        // Act
        await context.UsingTenantScopeAsync(scope => new JobsBackgroundTask().DoWorkAsync(scope.ServiceProvider, CancellationToken.None));
        var other = await WaitForRunAsync(context, otherId);

        // Assert
        Assert.True(other.Status == JobRunStatus.Succeeded, other.Error);

        // Don't leave the runs executing after the test.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var jobManager = scope.ServiceProvider.GetRequiredService<IJobManager>();

            foreach (var runId in blocked)
            {
                await jobManager.CancelAsync(runId);
            }
        });
    }

    [Fact]
    public async Task BackgroundTask_RunOfAnUnavailableJob_FailsAfterAWhileWithItsParent()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var parentId = await CreateRunAsync(context, new TestJobParameters { Key = NewKey() }, run =>
        {
            run.Status = JobRunStatus.Waiting;
            run.Attempt = 1;
        });
        var oldId = await CreateRunAsync(context, new TestJobParameters { Key = NewKey() }, run =>
        {
            run.JobName = "UnavailableJob";
            run.DueUtc = DateTime.UtcNow.AddDays(-2);
            run.ParentRunId = parentId;
            run.ParentAttempt = 1;
        });
        var recentId = await CreateRunAsync(context, new TestJobParameters { Key = NewKey() }, run =>
        {
            run.JobName = "UnavailableJob";
            run.DueUtc = DateTime.UtcNow.AddHours(-2);
        });

        // Act
        await context.UsingTenantScopeAsync(scope => new JobsBackgroundTask().DoWorkAsync(scope.ServiceProvider, CancellationToken.None));

        // Assert
        var old = await GetRunAsync(context, oldId);
        Assert.Equal(JobRunStatus.Failed, old.Status);
        Assert.Contains("not available", old.Error, StringComparison.Ordinal);
        Assert.Equal(JobRunStatus.Failed, (await GetRunAsync(context, parentId)).Status);

        // Another server may still have the job, such as while a new version is being deployed.
        Assert.Equal(JobRunStatus.Queued, (await GetRunAsync(context, recentId)).Status);
    }

    [Fact]
    public async Task Save_DisabledScheduleOfAnUnavailableJob_SavesIt()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var schedule = new JobSchedule { JobName = "UnavailableJob", Cron = "0 0 * * *", IsEnabled = false };

        // Act
        await context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<IJobScheduleManager>().SaveAsync(schedule));

        // Assert
        await context.UsingTenantScopeAsync(async scope => Assert.NotNull(await scope.ServiceProvider.GetRequiredService<IJobScheduleManager>().GetAsync(schedule.ScheduleId)));
    }

    [Fact]
    public async Task QueueDue_SeveralServersAtOnce_QueuesOneRun()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var key = NewKey();
        string scheduleId = null;

        await context.UsingTenantScopeAsync(async scope =>
        {
            var manager = scope.ServiceProvider.GetRequiredService<IJobScheduleManager>();
            var schedule = new JobSchedule
            {
                Name = "Every day",
                JobName = TestJob.Name,
                Cron = "0 3 * * *",
                Parameters = JObject.FromObject(new TestJobParameters { Key = key }),
            };

            await manager.SaveAsync(schedule);
            scheduleId = schedule.ScheduleId;

            Assert.True(schedule.NextOccurrenceUtc > DateTime.UtcNow);

            // The schedule is due.
            schedule.NextOccurrenceUtc = DateTime.UtcNow.AddMinutes(-5);
            await scope.ServiceProvider.GetRequiredService<ISession>().SaveAsync(schedule, collection: JobRun.Collection);
        });

        // Act: each scope stands for a server whose background task finds the due schedule.
        await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => Task.Run(() =>
            context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<JobScheduleManager>().QueueDueAsync()))));

        // Assert
        Assert.Equal(1, await CountRunsAsync(context, index => index.ScheduleId == scheduleId));

        JobSchedule saved = null;
        await context.UsingTenantScopeAsync(async scope => saved = await scope.ServiceProvider.GetRequiredService<IJobScheduleManager>().GetAsync(scheduleId));

        Assert.True(saved.NextOccurrenceUtc > DateTime.UtcNow);
        Assert.NotNull(saved.LastRunId);

        var run = await WaitForRunAsync(context, saved.LastRunId);
        Assert.True(run.Status == JobRunStatus.Succeeded, run.Error);
        Assert.Equal(JobTriggers.Schedule, run.Trigger);
        Assert.Equal("Every day", run.Title);
        Assert.Equal(1, TestJob.GetState(key).Executions);
    }

    [Theory]

    // Neither time zone has daylight saving time, so noon is always the same time in UTC.
    [InlineData("Asia/Tokyo", 3, 0)]
    [InlineData("Asia/Kolkata", 6, 30)]
    public async Task Save_ScheduleWithATimeZone_ComputesItsNextOccurrenceInIt(string timeZoneId, int utcHour, int utcMinute)
    {
        // Arrange
        using var context = await CreateContextAsync();
        var schedule = new JobSchedule { JobName = TestJob.Name, Cron = "0 12 * * *", TimeZoneId = timeZoneId };

        // Act
        await context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<IJobScheduleManager>().SaveAsync(schedule));

        JobSchedule saved = null;
        await context.UsingTenantScopeAsync(async scope => saved = await scope.ServiceProvider.GetRequiredService<IJobScheduleManager>().GetAsync(schedule.ScheduleId));

        // Assert
        Assert.Equal(timeZoneId, saved.TimeZoneId);
        Assert.Equal(timeZoneId, saved.NextOccurrenceTimeZoneId);
        Assert.Equal(new TimeSpan(utcHour, utcMinute, 0), saved.NextOccurrenceUtc.Value.TimeOfDay);
        Assert.True(saved.NextOccurrenceUtc > DateTime.UtcNow);
    }

    [Fact]
    public async Task Save_ScheduleWithAnUnknownTimeZone_Throws()
    {
        // Arrange
        using var context = await CreateContextAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var manager = scope.ServiceProvider.GetRequiredService<IJobScheduleManager>();
            var schedule = new JobSchedule { JobName = TestJob.Name, Cron = "0 12 * * *", TimeZoneId = "Nowhere/Unknown" };

            // Act & Assert
            Assert.False(manager.IsValidTimeZone("Nowhere/Unknown"));
            Assert.True(manager.IsValidTimeZone("Europe/Paris"));
            Assert.True(manager.IsValidTimeZone(null));

            await Assert.ThrowsAsync<ArgumentException>(() => manager.SaveAsync(schedule));
        });
    }

    [Fact]
    public async Task RefreshNextOccurrences_SiteTimeZoneChanged_MovesTheSchedulesThatFollowIt()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var following = new JobSchedule { JobName = TestJob.Name, Cron = "0 12 * * *" };
        var pinned = new JobSchedule { JobName = TestJob.Name, Cron = "0 12 * * *", TimeZoneId = "Asia/Tokyo" };

        await SetSiteTimeZoneAsync(context, "Asia/Tokyo");

        await context.UsingTenantScopeAsync(async scope =>
        {
            var manager = scope.ServiceProvider.GetRequiredService<IJobScheduleManager>();

            await manager.SaveAsync(following);
            await manager.SaveAsync(pinned);
        });

        Assert.Null(following.TimeZoneId);
        Assert.Equal("Asia/Tokyo", following.NextOccurrenceTimeZoneId);
        Assert.Equal(new TimeSpan(3, 0, 0), following.NextOccurrenceUtc.Value.TimeOfDay);

        // Act: the time zone of the site changes, and the background task of a server runs.
        await SetSiteTimeZoneAsync(context, "Asia/Kolkata");
        await context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<JobScheduleManager>().RefreshNextOccurrencesAsync());

        JobSchedule savedFollowing = null;
        JobSchedule savedPinned = null;

        await context.UsingTenantScopeAsync(async scope =>
        {
            var manager = scope.ServiceProvider.GetRequiredService<IJobScheduleManager>();

            savedFollowing = await manager.GetAsync(following.ScheduleId);
            savedPinned = await manager.GetAsync(pinned.ScheduleId);
        });

        // Assert: noon is now the one of the new time zone, without waiting for the run of the previous one.
        Assert.Equal("Asia/Kolkata", savedFollowing.NextOccurrenceTimeZoneId);
        Assert.Equal(new TimeSpan(6, 30, 0), savedFollowing.NextOccurrenceUtc.Value.TimeOfDay);

        // The schedule with its own time zone stays in it.
        Assert.Equal("Asia/Tokyo", savedPinned.NextOccurrenceTimeZoneId);
        Assert.Equal(new TimeSpan(3, 0, 0), savedPinned.NextOccurrenceUtc.Value.TimeOfDay);
    }

    [Fact]
    public async Task RefreshNextOccurrences_OccurrenceAlreadyDue_LeavesItToCreateItsRun()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var schedule = new JobSchedule { JobName = TestJob.Name, Cron = "0 12 * * *" };
        var due = DateTime.UtcNow.AddMinutes(-5);

        await SetSiteTimeZoneAsync(context, "Asia/Tokyo");

        await context.UsingTenantScopeAsync(async scope =>
        {
            await scope.ServiceProvider.GetRequiredService<IJobScheduleManager>().SaveAsync(schedule);

            schedule.NextOccurrenceUtc = due;
            await scope.ServiceProvider.GetRequiredService<ISession>().SaveAsync(schedule, collection: JobRun.Collection);
        });

        // Act
        await SetSiteTimeZoneAsync(context, "Asia/Kolkata");
        await context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<JobScheduleManager>().RefreshNextOccurrencesAsync());

        JobSchedule saved = null;
        await context.UsingTenantScopeAsync(async scope => saved = await scope.ServiceProvider.GetRequiredService<IJobScheduleManager>().GetAsync(schedule.ScheduleId));

        // Assert
        Assert.Equal(due, saved.NextOccurrenceUtc.Value, TimeSpan.FromSeconds(1));
        Assert.Equal("Asia/Tokyo", saved.NextOccurrenceTimeZoneId);
    }

    [Fact]
    public async Task List_JobDeclaringASchedule_CreatesItOnce()
    {
        // Arrange
        using var context = await CreateContextAsync();
        IReadOnlyList<JobSchedule> first = [];
        IReadOnlyList<JobSchedule> second = [];

        // Act
        await context.UsingTenantScopeAsync(async scope => first = await scope.ServiceProvider.GetRequiredService<IJobScheduleManager>().ListAsync());
        await context.UsingTenantScopeAsync(async scope => second = await scope.ServiceProvider.GetRequiredService<IJobScheduleManager>().ListAsync());

        // Assert
        var declared = Assert.Single(second, schedule => schedule.JobName == TestJob.DeclaredScheduleName);
        Assert.Single(first, schedule => schedule.JobName == TestJob.DeclaredScheduleName);
        Assert.True(declared.IsDeclared);
        Assert.True(declared.IsEnabled);
        Assert.Equal(TestJob.DeclaredScheduleName, declared.ScheduleId);
        Assert.Equal("0 0 1 1 *", declared.Cron);
        Assert.NotNull(declared.NextOccurrenceUtc);

        // A declared schedule can't be deleted.
        var deleted = true;
        await context.UsingTenantScopeAsync(async scope => deleted = await scope.ServiceProvider.GetRequiredService<IJobScheduleManager>().DeleteAsync(declared.ScheduleId));
        Assert.False(deleted);
    }

    [Fact]
    public async Task BackgroundTask_AbandonedRunWithoutAttemptsLeft_Fails()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var key = NewKey();
        var runId = await CreateRunAsync(context, new TestJobParameters { Key = key }, run =>
        {
            run.Status = JobRunStatus.Running;
            run.NodeId = "another-server";
            run.Attempt = 1;
            run.StartedUtc = DateTime.UtcNow.AddHours(-2);
            run.HeartbeatUtc = DateTime.UtcNow.AddHours(-1);
        });

        // Act
        await context.UsingTenantScopeAsync(scope => new JobsBackgroundTask().DoWorkAsync(scope.ServiceProvider, CancellationToken.None));
        var run = await GetRunAsync(context, runId);

        // Assert
        Assert.Equal(JobRunStatus.Failed, run.Status);
        Assert.Equal("The server that was executing the run stopped.", run.Error);
        Assert.Equal(0, TestJob.GetState(key).Executions);
    }

    [Fact]
    public async Task BackgroundTask_AbandonedRunWithAttemptsLeft_RunsAgain()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var key = NewKey();
        var runId = await CreateRunAsync(context, new TestJobParameters { Key = key }, run =>
        {
            run.Status = JobRunStatus.Running;
            run.NodeId = "another-server";
            run.Attempt = 1;
            run.MaxAttempts = 2;
            run.StartedUtc = DateTime.UtcNow.AddHours(-2);
            run.HeartbeatUtc = DateTime.UtcNow.AddHours(-1);
        });

        // Act
        await context.UsingTenantScopeAsync(scope => new JobsBackgroundTask().DoWorkAsync(scope.ServiceProvider, CancellationToken.None));
        var run = await WaitForRunAsync(context, runId);

        // Assert
        Assert.True(run.Status == JobRunStatus.Succeeded, run.Error);
        Assert.Equal(2, run.Attempt);
        Assert.NotEqual("another-server", run.NodeId);
        Assert.Equal(1, TestJob.GetState(key).Executions);
    }

    [Fact]
    public async Task BackgroundTask_RunOfAnotherServerThatReports_IsLeftAlone()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var key = NewKey();
        var runId = await CreateRunAsync(context, new TestJobParameters { Key = key }, run =>
        {
            run.Status = JobRunStatus.Running;
            run.NodeId = "another-server";
            run.Attempt = 1;
            run.StartedUtc = DateTime.UtcNow.AddHours(-2);
            run.HeartbeatUtc = DateTime.UtcNow.AddSeconds(-5);
        });

        // Act
        await context.UsingTenantScopeAsync(scope => new JobsBackgroundTask().DoWorkAsync(scope.ServiceProvider, CancellationToken.None));
        var run = await GetRunAsync(context, runId);

        // Assert
        Assert.Equal(JobRunStatus.Running, run.Status);
        Assert.Equal("another-server", run.NodeId);
    }

    [Fact]
    public async Task Enqueue_JobNotKeepingSucceededRuns_OnlyKeepsTheLastOneAndTheFailedOnes()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var firstId = await EnqueueTransientAsync(context, new TestJobParameters { Key = NewKey() });
        var first = await WaitForRunAsync(context, firstId);
        var failed = await WaitForRunAsync(context, await EnqueueTransientAsync(context, new TestJobParameters { Key = NewKey(), FailCount = 1 }));

        // Act
        var lastId = await EnqueueTransientAsync(context, new TestJobParameters { Key = NewKey() });
        var last = await WaitForRunAsync(context, lastId);
        await WaitForDeletionAsync(context, firstId);

        // Assert
        Assert.Equal(JobRunStatus.Succeeded, first.Status);
        Assert.Equal(JobRunStatus.Failed, failed.Status);
        Assert.Equal(JobRunStatus.Succeeded, last.Status);
        Assert.NotNull(await GetRunAsync(context, failed.RunId));
        Assert.NotNull(await GetRunAsync(context, lastId));
    }

    [Fact]
    public async Task Enqueue_JobNotKeepingSucceededRunsWithASchedule_KeepsTheRunTheScheduleRefersTo()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var schedule = new JobSchedule { JobName = TestJob.TransientManualName, Cron = "0 3 * * *" };

        await context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<IJobScheduleManager>().SaveAsync(schedule));

        var withoutScheduleId = await RunTransientAsync(scheduleId: null);
        var occurrenceId = await RunTransientAsync(schedule.ScheduleId);

        await context.UsingTenantScopeAsync(async scope =>
        {
            var manager = scope.ServiceProvider.GetRequiredService<IJobScheduleManager>();
            var saved = await manager.GetAsync(schedule.ScheduleId);

            saved.LastRunId = occurrenceId;
            await manager.SaveAsync(saved);
        });

        // Act: the schedule is run by hand, twice, which doesn't change the run of its last occurrence.
        var firstManualId = await RunTransientAsync(schedule.ScheduleId);
        var lastManualId = await RunTransientAsync(schedule.ScheduleId);
        await WaitForDeletionAsync(context, firstManualId);

        // Assert
        Assert.NotNull(await GetRunAsync(context, withoutScheduleId));
        Assert.NotNull(await GetRunAsync(context, occurrenceId));
        Assert.NotNull(await GetRunAsync(context, lastManualId));

        async Task<string> RunTransientAsync(string scheduleId)
        {
            var runId = await EnqueueTransientAsync(context, new TestJobParameters { Key = NewKey() }, TestJob.TransientManualName, request => request.ScheduleId = scheduleId);
            var run = await WaitForRunAsync(context, runId);

            Assert.True(run.Status == JobRunStatus.Succeeded, run.Error);

            return runId;
        }
    }

    [Fact]
    public async Task Rerun_CompletedRun_QueuesANewRun()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var key = NewKey();
        string runId = null;
        await context.UsingTenantScopeAsync(async scope => runId = (await scope.ServiceProvider.GetRequiredService<IJobManager>()
            .EnqueueAsync(TestJob.ManualName, new TestJobParameters { Key = key }, request => request.Title = "Again")).RunId);
        await WaitForRunAsync(context, runId);

        // Act
        string rerunId = null;
        await context.UsingTenantScopeAsync(async scope => rerunId = (await scope.ServiceProvider.GetRequiredService<IJobManager>().RerunAsync(runId, "someone"))?.RunId);
        var rerun = await WaitForRunAsync(context, rerunId);

        // Assert
        Assert.NotEqual(runId, rerunId);
        Assert.True(rerun.Status == JobRunStatus.Succeeded, rerun.Error);
        Assert.Equal("Again", rerun.Title);
        Assert.Equal(JobTriggers.Manual, rerun.Trigger);
        Assert.Equal("someone", rerun.TriggeredBy);
        Assert.Equal(2, TestJob.GetState(key).Executions);
    }

    [Fact]
    public async Task Rerun_RunOfJobThatCantBeRunManually_IsRefused()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var key = NewKey();
        var runId = await EnqueueAsync(context, new TestJobParameters { Key = key });
        await WaitForRunAsync(context, runId);

        // Act
        JobRun rerun = null;
        await context.UsingTenantScopeAsync(async scope => rerun = await scope.ServiceProvider.GetRequiredService<IJobManager>().RerunAsync(runId, "someone"));

        // Assert
        Assert.Null(rerun);
        Assert.Equal(1, TestJob.GetState(key).Executions);
    }

    [Fact]
    public async Task Delete_RunThatDidNotEnd_IsRefused()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var runId = await EnqueueAsync(context, new TestJobParameters { Key = NewKey() }, request => request.DueUtc = DateTime.UtcNow.AddHours(1));

        // Act
        var deleted = true;
        await context.UsingTenantScopeAsync(async scope => deleted = await scope.ServiceProvider.GetRequiredService<IJobManager>().DeleteAsync(runId));

        // Assert
        Assert.False(deleted);
        Assert.NotNull(await GetRunAsync(context, runId));
    }

    private static string NewKey() => Guid.NewGuid().ToString("n");

    private static async Task<User> CreateUserAsync(SiteContext context, bool isEnabled)
    {
        var name = "u" + NewKey();
        var user = new User { UserName = name, Email = $"{name}@example.com", IsEnabled = isEnabled };

        await context.UsingTenantScopeAsync(async scope =>
        {
            var result = await scope.ServiceProvider.GetRequiredService<UserManager<IUser>>().CreateAsync(user, "Password1!");

            Assert.True(result.Succeeded, string.Join(", ", result.Errors.Select(error => error.Description)));
        });

        return user;
    }

    // The handlers are called once the end of the run is saved.
    private static async Task<string> WaitForHandlerAsync(string runId)
    {
        var stopwatch = Stopwatch.StartNew();

        while (stopwatch.Elapsed < TimeSpan.FromSeconds(30))
        {
            if (TestJobRunHandler.UserNames.TryGetValue(runId, out var userName))
            {
                return userName;
            }

            await Task.Delay(50, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException("The handlers of the end of the run weren't called.");
    }

    private static Task SetSiteTimeZoneAsync(SiteContext context, string timeZoneId)
    {
        return context.UsingTenantScopeAsync(async scope =>
        {
            var siteService = scope.ServiceProvider.GetRequiredService<ISiteService>();
            var site = await siteService.LoadSiteSettingsAsync();

            site.TimeZoneId = timeZoneId;
            await siteService.UpdateSiteSettingsAsync(site);
        });
    }

    private static async Task<string> EnqueueAsync(SiteContext context, TestJobParameters parameters, Action<JobRequest> configure = null)
    {
        string runId = null;

        await context.UsingTenantScopeAsync(async scope =>
        {
            runId = (await scope.ServiceProvider.GetRequiredService<IJobManager>().EnqueueAsync<TestJob>(parameters, configure)).RunId;
        });

        return runId;
    }

    // Queues a run of a job that doesn't keep its succeeded runs.
    private static async Task<string> EnqueueTransientAsync(SiteContext context, TestJobParameters parameters, string jobName = TestJob.TransientName, Action<JobRequest> configure = null)
    {
        string runId = null;

        await context.UsingTenantScopeAsync(async scope =>
        {
            runId = (await scope.ServiceProvider.GetRequiredService<IJobManager>().EnqueueAsync(jobName, parameters, configure)).RunId;
        });

        return runId;
    }

    // The previous runs are deleted once the end of the run is saved.
    private static async Task WaitForDeletionAsync(SiteContext context, string runId)
    {
        var stopwatch = Stopwatch.StartNew();

        while (stopwatch.Elapsed < TimeSpan.FromSeconds(60))
        {
            if (await GetRunAsync(context, runId) is null)
            {
                return;
            }

            await Task.Delay(100, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException("The run wasn't deleted.");
    }

    // Saves a run without telling this server to execute it, as if another server had queued it.
    private static async Task<string> CreateRunAsync(SiteContext context, TestJobParameters parameters, Action<JobRun> alter = null)
    {
        var run = new JobRun
        {
            RunId = Guid.NewGuid().ToString("n")[..26],
            JobName = TestJob.Name,
            Status = JobRunStatus.Queued,
            Trigger = JobTriggers.Code,
            Parameters = JObject.FromObject(parameters),
            CreatedUtc = DateTime.UtcNow,
            DueUtc = DateTime.UtcNow,
        };

        alter?.Invoke(run);

        await context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<ISession>().SaveAsync(run, collection: JobRun.Collection));

        return run.RunId;
    }

    private static async Task<IReadOnlyList<JobRun>> ListChildrenAsync(SiteContext context, string runId)
    {
        IReadOnlyList<JobRun> children = [];

        await context.UsingTenantScopeAsync(async scope => children = await scope.ServiceProvider.GetRequiredService<IJobManager>().ListChildrenAsync(runId));

        return children;
    }

    private static async Task<JobRun> GetRunAsync(SiteContext context, string runId)
    {
        JobRun run = null;

        await context.UsingTenantScopeAsync(async scope => run = await scope.ServiceProvider.GetRequiredService<IJobManager>().GetAsync(runId));

        return run;
    }

    private static async Task<int> CountRunsAsync(SiteContext context, System.Linq.Expressions.Expression<Func<JobRunIndex, bool>> predicate)
    {
        var count = 0;

        await context.UsingTenantScopeAsync(async scope =>
        {
            count = await scope.ServiceProvider.GetRequiredService<ISession>().QueryIndex(predicate, collection: JobRun.Collection).CountAsync();
        });

        return count;
    }

    private static async Task<JobRun> WaitForRunAsync(SiteContext context, string runId, Func<JobRun, bool> until = null, bool dispatch = false)
    {
        Assert.NotNull(runId);

        until ??= run => run.IsCompleted;

        var stopwatch = Stopwatch.StartNew();
        JobRun run = null;

        while (stopwatch.Elapsed < TimeSpan.FromSeconds(90))
        {
            run = await GetRunAsync(context, runId);

            if (run is not null && until(run))
            {
                return run;
            }

            if (dispatch && run?.Status == JobRunStatus.Queued)
            {
                // What the background task of a server does every minute.
                await context.UsingTenantScopeAsync(scope =>
                {
                    scope.ServiceProvider.GetRequiredService<JobRunDispatcher>().Dispatch(runId);

                    return Task.CompletedTask;
                });
            }

            await Task.Delay(100);
        }

        throw new TimeoutException($"The run didn't reach the expected state; its status is {run?.Status}, its error '{run?.Error}'.");
    }

    private static async Task<SiteContext> CreateContextAsync()
    {
        var context = new SiteContext();
        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
            var features = (await featuresManager.GetAvailableFeaturesAsync())
                .Where(feature => feature.Id is "OrchardCore.Jobs")
                .ToList();

            await featuresManager.UpdateFeaturesAsync([], features, force: true);
        });
        await DataPipelineTestSites.WaitForFeaturesAsync(context);

        return context;
    }
}
