using System.Diagnostics;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.Jobs;
using OrchardCore.Jobs.Indexes;
using OrchardCore.Jobs.Models;
using OrchardCore.Locking;
using OrchardCore.Locking.Distributed;
using OrchardCore.Security.Permissions;
using OrchardCore.Tests.Apis.Context;
using OrchardCore.Tests.Modules.OrchardCore.Jobs;
using OrchardCore.Workflows;
using OrchardCore.Workflows.Activities;
using OrchardCore.Workflows.Events;
using OrchardCore.Workflows.Jobs;
using OrchardCore.Workflows.Models;
using OrchardCore.Workflows.Services;
using YesSql;
using ISession = YesSql.ISession;

namespace OrchardCore.Tests.Modules.OrchardCore.Workflows;

public sealed class JobWorkflowTests
{
    [Fact]
    public async Task RunJobTask_WaitingForTheRun_ResumesTheWorkflowWithTheRun()
    {
        // Arrange
        using var context = await JobsTestSite.CreateAsync("OrchardCore.Workflows");
        var key = Guid.NewGuid().ToString("n");
        var workflowTypeId = await CreateWorkflowTypeAsync(context, RunActivity(TestJob.ManualName, key));

        // Act
        var workflowId = await StartWorkflowAsync(context, workflowTypeId, WorkflowStatus.Halted);
        var run = await WaitForResumedRunAsync(context, workflowTypeId, workflowId);

        // Assert
        Assert.Equal(nameof(JobRunStatus.Succeeded), run["Status"]?.GetValue<string>());
        Assert.Equal(TestJob.ManualName, run["JobName"]?.GetValue<string>());
        Assert.Equal("From a workflow", run["Title"]?.GetValue<string>());
        Assert.Equal(1, run["Result"]?["Executions"]?.GetValue<int>());
        Assert.Equal(1, TestJob.GetState(key).Executions);
    }

    [Fact]
    public async Task RunJobTask_RunThatFails_ResumesTheWorkflowWithItsError()
    {
        // Arrange
        using var context = await JobsTestSite.CreateAsync("OrchardCore.Workflows");
        var key = Guid.NewGuid().ToString("n");
        var workflowTypeId = await CreateWorkflowTypeAsync(context, RunActivity(TestJob.ManualName, key, failCount: 1));

        // Act
        var workflowId = await StartWorkflowAsync(context, workflowTypeId, WorkflowStatus.Halted);
        var run = await WaitForResumedRunAsync(context, workflowTypeId, workflowId);

        // Assert
        Assert.Equal(nameof(JobRunStatus.Failed), run["Status"]?.GetValue<string>());
        Assert.Equal("Test failure 1", run["Error"]?.GetValue<string>());
    }

    [Fact]
    public async Task RunJobTask_InstanceLockedWhenTheRunEnds_ResumesTheWorkflowLater()
    {
        // Arrange: an atomic workflow doesn't wait for long for the lock of its instance.
        using var context = await JobsTestSite.CreateAsync("OrchardCore.Workflows");
        var key = Guid.NewGuid().ToString("n");
        var activity = RunActivity(TestJob.TransientManualName, key);
        activity.Properties["Parameters"] = new JsonObject { ["Expression"] = $$"""{ "Key": "{{key}}", "DelayMilliseconds": 2000 }""" };
        var workflowTypeId = await CreateWorkflowTypeAsync(context, activity);

        await context.UsingTenantScopeAsync(async scope =>
        {
            var store = scope.ServiceProvider.GetRequiredService<IWorkflowTypeStore>();
            var workflowType = await store.GetAsync(workflowTypeId);
            workflowType.LockTimeout = 100;
            workflowType.LockExpiration = 60_000;
            await store.SaveAsync(workflowType);
        });

        // Act: another process holds the instance when the run ends, and when it is tried again for the first time.
        var workflowId = await StartWorkflowAsync(context, workflowTypeId, WorkflowStatus.Halted);
        ILocker locker = null;
        await context.UsingTenantScopeAsync(async scope => (locker, _) = await scope.ServiceProvider.GetRequiredService<IDistributedLock>()
            .TryAcquireLockAsync($"WFI_{workflowId}_LOCK", TimeSpan.FromSeconds(5)));
        Assert.NotNull(locker);

        var resumption = await WaitForResumptionAsync(context, run => run.Attempt == 1 && run.Status == JobRunStatus.Queued);
        Assert.Equal(WorkflowStatus.Halted, Assert.Single(await ListInstancesAsync(context, workflowTypeId)).Status);
        await locker.DisposeAsync();

        // Assert: the workflow gets the run as it ended, which was deleted in the meantime.
        var run = await WaitForResumedRunAsync(context, workflowTypeId, workflowId);

        Assert.Equal(workflowId, resumption.CorrelationId);
        Assert.Equal(nameof(JobRunStatus.Succeeded), run["Status"]?.GetValue<string>());
        Assert.Equal(1, run["Result"]?["Executions"]?.GetValue<int>());
        Assert.Equal(1, TestJob.GetState(key).Executions);
    }

    [Theory]
    [InlineData(TestJob.RestrictedName, null, false)]
    [InlineData(TestJob.RestrictedName, TestJob.RestrictedName, true)]
    [InlineData(TestJob.ManualName, null, true)]
    public async Task RunJobTaskEditor_UserWithoutThePermissionOfTheJob_CanOnlyKeepIt(string jobName, string currentJobName, bool isValid)
    {
        // Arrange
        using var context = await JobsTestSite.CreateAsync("OrchardCore.Workflows");

        // Act
        var (errors, jobs) = await UpdateRunJobTaskAsync(context, currentJobName, "{}", jobName, "{}", WorkflowsPermissions.ManageWorkflows);

        // Assert
        Assert.Equal(isValid, errors.Length == 0);
        Assert.Contains(TestJob.ManualName, jobs);
        Assert.Equal(currentJobName == TestJob.RestrictedName, jobs.Contains(TestJob.RestrictedName));
    }

    [Fact]
    public async Task RunJobTaskEditor_UserWithoutThePermissionOfTheJob_CannotChangeItsParameters()
    {
        // Arrange
        using var context = await JobsTestSite.CreateAsync("OrchardCore.Workflows");

        // Act
        var (denied, _) = await UpdateRunJobTaskAsync(context, TestJob.RestrictedName, "{}", TestJob.RestrictedName, "{ \"Key\": \"other\" }", WorkflowsPermissions.ManageWorkflows);
        var (allowed, jobs) = await UpdateRunJobTaskAsync(context, TestJob.RestrictedName, "{}", TestJob.RestrictedName, "{ \"Key\": \"other\" }", WorkflowsPermissions.ManageWorkflows, TestJob.RestrictedPermission);

        var (sameWithOtherLineEndings, _) = await UpdateRunJobTaskAsync(context, TestJob.RestrictedName, "{\n}", TestJob.RestrictedName, "{\r\n}", WorkflowsPermissions.ManageWorkflows);

        // Assert
        Assert.Empty(sameWithOtherLineEndings);
        Assert.Contains("permission", Assert.Single(denied), StringComparison.Ordinal);
        Assert.Empty(allowed);
        Assert.Contains(TestJob.RestrictedName, jobs);
    }

    [Fact]
    public async Task RunJobTask_JobThatCannotBeRunManually_DoesNotQueueARun()
    {
        // Arrange
        using var context = await JobsTestSite.CreateAsync("OrchardCore.Workflows");
        var key = Guid.NewGuid().ToString("n");
        var workflowTypeId = await CreateWorkflowTypeAsync(context, RunActivity(TestJob.Name, key));

        // Act: the task follows its Failed outcome at once, so the workflow ends.
        await StartWorkflowAsync(context, workflowTypeId, WorkflowStatus.Finished);
        await Task.Delay(500, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(0, TestJob.GetState(key).Executions);
    }

    [Fact]
    public async Task JobRunCompletedEvent_RunOfTheJobEnds_StartsTheWorkflow()
    {
        // Arrange
        using var context = await JobsTestSite.CreateAsync("OrchardCore.Workflows");
        var workflowTypeId = await CreateWorkflowTypeAsync(context, new ActivityRecord
        {
            ActivityId = "completed",
            Name = nameof(JobRunCompletedEvent),
            IsStart = true,
            Properties = new JsonObject { ["JobName"] = TestJob.Name, ["Status"] = nameof(JobRunStatus.Succeeded) },
        });

        // Act: only the run of the job that succeeds starts the workflow.
        string succeededRunId = null;
        string failedRunId = null;
        string otherRunId = null;

        await context.UsingTenantScopeAsync(async scope =>
        {
            var jobManager = scope.ServiceProvider.GetRequiredService<IJobManager>();
            succeededRunId = (await jobManager.EnqueueAsync(TestJob.Name, new TestJobParameters { Key = Guid.NewGuid().ToString("n") })).RunId;
            failedRunId = (await jobManager.EnqueueAsync(TestJob.Name, new TestJobParameters { Key = Guid.NewGuid().ToString("n"), FailCount = 1 })).RunId;
            otherRunId = (await jobManager.EnqueueAsync(TestJob.ManualName, new TestJobParameters { Key = Guid.NewGuid().ToString("n") })).RunId;
        });

        await JobsTestSite.WaitForRunAsync(context, succeededRunId);
        await JobsTestSite.WaitForRunAsync(context, failedRunId);
        await JobsTestSite.WaitForRunAsync(context, otherRunId);

        // Assert
        var stopwatch = Stopwatch.StartNew();
        var started = 0;

        while (started == 0 && stopwatch.Elapsed < TimeSpan.FromSeconds(30))
        {
            await Task.Delay(250, TestContext.Current.CancellationToken);
            await context.UsingTenantScopeAsync(async scope => started = await scope.ServiceProvider.GetRequiredService<IWorkflowStore>().CountAsync(workflowTypeId));
        }

        // The handlers of the other runs had the time to run as well.
        await Task.Delay(1000, TestContext.Current.CancellationToken);
        await context.UsingTenantScopeAsync(async scope => started = await scope.ServiceProvider.GetRequiredService<IWorkflowStore>().CountAsync(workflowTypeId));

        Assert.Equal(1, started);
    }

    [Fact]
    public async Task JobRunCompletedEvent_CorrelatedInstanceThatWaits_ResumesIt()
    {
        // Arrange
        using var context = await JobsTestSite.CreateAsync("OrchardCore.Workflows");
        var workflowTypeId = await CreateWorkflowTypeAsync(context, new ActivityRecord
        {
            ActivityId = "start",
            Name = nameof(StartedByWorkflowEvent),
            IsStart = true,
            Properties = [],
        }, new ActivityRecord
        {
            ActivityId = "completed",
            Name = nameof(JobRunCompletedEvent),
            Properties = new JsonObject { ["JobName"] = TestJob.ManualName },
        });

        await RunWorkflowAsync(context, workflowTypeId, "correlated");
        Assert.Equal(WorkflowStatus.Halted, Assert.Single(await ListInstancesAsync(context, workflowTypeId)).Status);

        // Act
        await context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<IJobManager>()
            .EnqueueAsync(TestJob.ManualName, new TestJobParameters { Key = Guid.NewGuid().ToString("n") }));

        // Assert
        var instance = await WaitForInstanceAsync(context, workflowTypeId, workflow => workflow.Status == WorkflowStatus.Finished);
        Assert.Equal("correlated", instance.CorrelationId);
    }

    [Fact]
    public async Task JobRunCompletedEvent_RunQueuedByTheWorkflowItself_DoesNotStartItAgain()
    {
        // Arrange: the workflow starts on the runs of any job, and queues one.
        using var context = await JobsTestSite.CreateAsync("OrchardCore.Workflows");
        var key = Guid.NewGuid().ToString("n");
        var run = RunActivity(TestJob.ManualName, key);
        run.IsStart = false;

        var workflowTypeId = await CreateWorkflowTypeAsync(context, new ActivityRecord
        {
            ActivityId = "completed",
            Name = nameof(JobRunCompletedEvent),
            IsStart = true,
            Properties = [],
        }, run);

        // Act
        await context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<IJobManager>()
            .EnqueueAsync(TestJob.Name, new TestJobParameters { Key = Guid.NewGuid().ToString("n") }));
        await WaitForInstanceAsync(context, workflowTypeId, workflow => workflow.Status == WorkflowStatus.Finished);

        // The handler of the run the workflow queued had the time to run as well.
        await Task.Delay(1000, TestContext.Current.CancellationToken);

        // Assert
        Assert.Single(await ListInstancesAsync(context, workflowTypeId));
        Assert.Equal(1, TestJob.GetState(key).Executions);
    }

    [Fact]
    public async Task RunJobTask_ParallelBranches_ResumesTheWorkflowForEachRun()
    {
        // Arrange
        using var context = await JobsTestSite.CreateAsync("OrchardCore.Workflows");
        var key = Guid.NewGuid().ToString("n");
        var first = RunActivity(TestJob.ManualName, key);
        var second = RunActivity(TestJob.ManualName, key);
        first.ActivityId = "first";
        second.ActivityId = "second";
        first.IsStart = second.IsStart = false;

        var workflowTypeId = await CreateWorkflowTypeAsync(
            context,
            [
                new ActivityRecord { ActivityId = "fork", Name = nameof(ForkTask), IsStart = true, Properties = new JsonObject { ["Forks"] = new JsonArray("A", "B") } },
                first,
                second,
                new ActivityRecord { ActivityId = "join", Name = nameof(JoinTask), Properties = [] },
            ],
            [
                new Transition { SourceActivityId = "fork", SourceOutcomeName = "A", DestinationActivityId = "first" },
                new Transition { SourceActivityId = "fork", SourceOutcomeName = "B", DestinationActivityId = "second" },
                new Transition { SourceActivityId = "first", SourceOutcomeName = "Succeeded", DestinationActivityId = "join" },
                new Transition { SourceActivityId = "second", SourceOutcomeName = "Succeeded", DestinationActivityId = "join" },
            ]);

        // Act
        await StartWorkflowAsync(context, workflowTypeId, WorkflowStatus.Halted);

        // Assert: the join only completes when no branch overwrote the other.
        await WaitForInstanceAsync(context, workflowTypeId, workflow => workflow.Status == WorkflowStatus.Finished);
        Assert.Equal(2, TestJob.GetState(key).Executions);
    }

    [Fact]
    public async Task RunWorkflowJob_InstanceThatFaults_FailsAndKeepsTheInstance()
    {
        // Arrange
        using var context = await JobsTestSite.CreateAsync("OrchardCore.Workflows");
        var workflowTypeId = await CreateWorkflowTypeAsync(context, new ActivityRecord
        {
            ActivityId = "start",
            Name = nameof(StartedByWorkflowEvent),
            IsStart = true,
            Properties = [],
        }, new ActivityRecord
        {
            ActivityId = "fault",
            Name = nameof(ExecuteWorkflowTask),
            Properties = new JsonObject { ["WorkflowTypeId"] = "unknown" },
        });

        // Act
        var run = await RunWorkflowAsync(context, workflowTypeId, null);

        // Assert
        Assert.Equal(JobRunStatus.Failed, run.Status);
        Assert.Equal(WorkflowStatus.Faulted, Assert.Single(await ListInstancesAsync(context, workflowTypeId)).Status);
    }

    [Fact]
    public async Task RunWorkflowJob_OneInstancePerCorrelationThatWaits_DoesNotStartAnother()
    {
        // Arrange
        using var context = await JobsTestSite.CreateAsync("OrchardCore.Workflows");
        var workflowTypeId = await CreateWorkflowTypeAsync(context, new ActivityRecord
        {
            ActivityId = "start",
            Name = nameof(StartedByWorkflowEvent),
            IsStart = true,
            Properties = [],
        }, new ActivityRecord
        {
            ActivityId = "completed",
            Name = nameof(JobRunCompletedEvent),
            Properties = new JsonObject { ["JobName"] = "NoSuchJob" },
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var store = scope.ServiceProvider.GetRequiredService<IWorkflowTypeStore>();
            var workflowType = await store.GetAsync(workflowTypeId);
            workflowType.IsSingletonPerCorrelation = true;
            await store.SaveAsync(workflowType);
        });

        // Act
        await RunWorkflowAsync(context, workflowTypeId, "a");
        var second = await RunWorkflowAsync(context, workflowTypeId, "a");
        await RunWorkflowAsync(context, workflowTypeId, "b");

        // Assert
        Assert.True(second.Status == JobRunStatus.Succeeded, second.Error);
        Assert.Contains(second.Log, entry => entry.Message.Contains("no instance was started", StringComparison.Ordinal));
        Assert.Equal(["a", "b"], (await ListInstancesAsync(context, workflowTypeId)).Select(workflow => workflow.CorrelationId).Order());
    }

    [Fact]
    public async Task RunWorkflowJob_StartEventThatRefuses_Fails()
    {
        // Arrange: the event needs a run, which the job doesn't have.
        using var context = await JobsTestSite.CreateAsync("OrchardCore.Workflows");
        var workflowTypeId = await CreateWorkflowTypeAsync(context, new ActivityRecord
        {
            ActivityId = "completed",
            Name = nameof(JobRunCompletedEvent),
            IsStart = true,
            Properties = new JsonObject { ["JobName"] = "NoSuchJob" },
        });

        // Act
        var run = await RunWorkflowAsync(context, workflowTypeId, null);

        // Assert
        Assert.Equal(JobRunStatus.Failed, run.Status);
        Assert.Contains("didn't start", run.Error, StringComparison.Ordinal);
        Assert.Empty(await ListInstancesAsync(context, workflowTypeId));
    }

    [Fact]
    public async Task RunWorkflowJob_Workflow_StartsAnInstance()
    {
        // Arrange
        using var context = await JobsTestSite.CreateAsync("OrchardCore.Workflows");
        var workflowTypeId = await CreateWorkflowTypeAsync(context, new ActivityRecord
        {
            ActivityId = "start",
            Name = nameof(StartedByWorkflowEvent),
            IsStart = true,
            Properties = [],
        });

        // Act
        string runId = null;

        await context.UsingTenantScopeAsync(async scope =>
        {
            var run = await scope.ServiceProvider.GetRequiredService<IJobManager>().EnqueueAsync<RunWorkflowJob>(new RunWorkflowJobParameters
            {
                WorkflowTypeId = workflowTypeId,
                CorrelationId = "correlated",
            });

            runId = run.RunId;
        });

        var completed = await JobsTestSite.WaitForRunAsync(context, runId);

        // Assert
        Assert.True(completed.Status == JobRunStatus.Succeeded, completed.Error);
        Assert.Equal(nameof(WorkflowStatus.Finished), completed.Result?["Status"]?.GetValue<string>());
        Assert.False(string.IsNullOrEmpty(completed.Result?["WorkflowId"]?.GetValue<string>()));
    }

    [Fact]
    public async Task RunWorkflowJob_UnknownWorkflow_Fails()
    {
        // Arrange
        using var context = await JobsTestSite.CreateAsync("OrchardCore.Workflows");

        // Act
        string runId = null;

        await context.UsingTenantScopeAsync(async scope =>
        {
            runId = (await scope.ServiceProvider.GetRequiredService<IJobManager>().EnqueueAsync<RunWorkflowJob>(new RunWorkflowJobParameters { WorkflowTypeId = "unknown" })).RunId;
        });

        var completed = await JobsTestSite.WaitForRunAsync(context, runId);

        // Assert
        Assert.Equal(JobRunStatus.Failed, completed.Status);
        Assert.Contains("doesn't exist", completed.Error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Jobs_WorkflowsFeature_DeclareTheTrimmingSchedule()
    {
        // Arrange
        using var context = await JobsTestSite.CreateAsync("OrchardCore.Workflows");
        IReadOnlyList<JobSchedule> schedules = [];

        // Act
        await context.UsingTenantScopeAsync(async scope => schedules = await scope.ServiceProvider.GetRequiredService<IJobScheduleManager>().ListAsync());

        // Assert
        var trimming = Assert.Single(schedules, schedule => schedule.JobName == "WorkflowTrimming");
        Assert.Equal("0 0 * * *", trimming.Cron);
        Assert.True(trimming.IsEnabled);
        Assert.True(trimming.IsDeclared);

        // The trimming job runs.
        string runId = null;
        await context.UsingTenantScopeAsync(async scope => runId = (await scope.ServiceProvider.GetRequiredService<IJobManager>().EnqueueAsync("WorkflowTrimming")).RunId);

        var run = await JobsTestSite.WaitForRunAsync(context, runId);
        Assert.True(run.Status == JobRunStatus.Succeeded, run.Error);
    }

    private static ActivityRecord RunActivity(string jobName, string key, int failCount = 0)
    {
        return new()
        {
            ActivityId = "run",
            Name = nameof(RunJobTask),
            IsStart = true,
            Properties = new JsonObject
            {
                ["JobName"] = jobName,
                ["WaitForCompletion"] = true,
                ["RunTitle"] = new JsonObject { ["Expression"] = "From a workflow" },
                ["Parameters"] = new JsonObject { ["Expression"] = $$"""{ "Key": "{{key}}", "FailCount": {{failCount}} }""" },
            },
        };
    }

    // Posts the editor of the task as a user with the given permissions, and returns its errors and the jobs it lists.
    private static async Task<(string[] Errors, string[] Jobs)> UpdateRunJobTaskAsync(
        SiteContext context,
        string currentJobName,
        string currentParameters,
        string jobName,
        string parameters,
        params Permission[] permissions)
    {
        var modelState = new ModelStateDictionary();
        var updater = new Mock<IUpdateModel>();
        updater.SetupGet(model => model.ModelState).Returns(modelState);
        updater.Setup(model => model.TryUpdateModelAsync(It.IsAny<RunJobTaskViewModel>(), It.IsAny<string>()))
            .Callback<RunJobTaskViewModel, string>((model, _) =>
            {
                model.JobName = jobName;
                model.Parameters = parameters;
            })
            .ReturnsAsync(true);

        var permissionsKey = Guid.NewGuid().ToString("n");
        SiteStartup.PermissionsContexts[permissionsKey] = new PermissionsContext { UsePermissionsContext = true, AuthorizedPermissions = permissions };
        string[] jobs = [];

        await context.UsingTenantScopeAsync(async scope =>
        {
            SiteContext.HttpContextAccessor.HttpContext.Request.Headers["PermissionsContext"] = permissionsKey;

            var record = RunActivity(currentJobName, "unused");
            record.Properties["Parameters"] = new JsonObject { ["Expression"] = currentParameters };

            var activity = (await scope.ServiceProvider.GetRequiredService<IWorkflowManager>().CreateActivityExecutionContextAsync(record, record.Properties)).Activity;
            var displayManager = scope.ServiceProvider.GetRequiredService<IActivityDisplayManager>();

            var editor = await displayManager.BuildEditorAsync(activity, updater.Object, isNew: false, "", "");
            jobs = FindModel(editor).Jobs.Select(job => job.Name).ToArray();

            await displayManager.UpdateEditorAsync(activity, updater.Object, isNew: false, "", "");
        });

        return (modelState.Values.SelectMany(entry => entry.Errors).Select(error => error.ErrorMessage).ToArray(), jobs);

        static RunJobTaskViewModel FindModel(object item)
        {
            return item switch
            {
                RunJobTaskViewModel model => model,
                IShape shape => shape.Items.Cast<object>().Concat(shape.Properties.Values).Select(FindModel).FirstOrDefault(model => model is not null),
                _ => null,
            };
        }
    }

    private static async Task<JobRun> WaitForResumptionAsync(SiteContext context, Func<JobRun, bool> until)
    {
        var stopwatch = Stopwatch.StartNew();
        var jobName = WorkflowResumeJob.Name;
        JobRun run = null;

        while (stopwatch.Elapsed < TimeSpan.FromSeconds(60))
        {
            await context.UsingTenantScopeAsync(async scope => run = await scope.ServiceProvider.GetRequiredService<ISession>()
                .Query<JobRun, JobRunIndex>(index => index.JobName == jobName, collection: JobRun.Collection)
                .FirstOrDefaultAsync());

            if (run is not null && until(run))
            {
                return run;
            }

            await Task.Delay(100, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException($"The resumption didn't reach the expected state; its status is {run?.Status}.");
    }

    private static async Task<string> StartWorkflowAsync(SiteContext context, string workflowTypeId, WorkflowStatus expectedStatus)
    {
        string workflowId = null;

        await context.UsingTenantScopeAsync(async scope =>
        {
            var workflowType = await scope.ServiceProvider.GetRequiredService<IWorkflowTypeStore>().GetAsync(workflowTypeId);
            var workflowContext = await scope.ServiceProvider.GetRequiredService<IWorkflowManager>().StartWorkflowAsync(workflowType);
            workflowId = workflowContext.WorkflowId;

            Assert.Equal(expectedStatus, workflowContext.Status);
        });

        return workflowId;
    }

    // Waits for the workflow to resume and finish, and returns the run it was resumed with.
    private static async Task<JsonObject> WaitForResumedRunAsync(SiteContext context, string workflowTypeId, string workflowId)
    {
        var stopwatch = Stopwatch.StartNew();
        Workflow workflow = null;

        while (stopwatch.Elapsed < TimeSpan.FromSeconds(60))
        {
            await context.UsingTenantScopeAsync(async scope =>
            {
                // Finding a workflow by its identifier only finds the halted ones.
                workflow = (await scope.ServiceProvider.GetRequiredService<IWorkflowStore>().ListAsync(workflowTypeId))
                    .FirstOrDefault(item => item.WorkflowId == workflowId);
            });

            if (workflow?.Status == WorkflowStatus.Finished)
            {
                return Assert.IsType<JsonObject>(workflow.State["Output"]?[RunJobTask.RunKey]);
            }

            await Task.Delay(250, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException($"The workflow didn't resume; its status is {workflow?.Status}.");
    }

    private static async Task<JobRun> RunWorkflowAsync(SiteContext context, string workflowTypeId, string correlationId)
    {
        string runId = null;

        await context.UsingTenantScopeAsync(async scope => runId = (await scope.ServiceProvider.GetRequiredService<IJobManager>()
            .EnqueueAsync<RunWorkflowJob>(new RunWorkflowJobParameters { WorkflowTypeId = workflowTypeId, CorrelationId = correlationId })).RunId);

        return await JobsTestSite.WaitForRunAsync(context, runId);
    }

    private static async Task<List<Workflow>> ListInstancesAsync(SiteContext context, string workflowTypeId)
    {
        List<Workflow> workflows = [];

        await context.UsingTenantScopeAsync(async scope => workflows = (await scope.ServiceProvider.GetRequiredService<IWorkflowStore>().ListAsync(workflowTypeId)).ToList());

        return workflows;
    }

    private static async Task<Workflow> WaitForInstanceAsync(SiteContext context, string workflowTypeId, Func<Workflow, bool> until)
    {
        var stopwatch = Stopwatch.StartNew();
        List<Workflow> workflows = [];

        while (stopwatch.Elapsed < TimeSpan.FromSeconds(60))
        {
            workflows = await ListInstancesAsync(context, workflowTypeId);

            if (workflows.FirstOrDefault(until) is { } workflow)
            {
                return workflow;
            }

            await Task.Delay(250, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException($"No instance reached the expected state: {string.Join(", ", workflows.Select(workflow => $"{workflow.Status} {workflow.FaultMessage}"))}.");
    }

    // Each activity follows the Done outcome of the previous one.
    private static Task<string> CreateWorkflowTypeAsync(SiteContext context, params ActivityRecord[] activities)
    {
        var transitions = activities.Zip(activities.Skip(1), (source, destination) => new Transition
        {
            SourceActivityId = source.ActivityId,
            SourceOutcomeName = "Done",
            DestinationActivityId = destination.ActivityId,
        });

        return CreateWorkflowTypeAsync(context, activities, transitions);
    }

    private static async Task<string> CreateWorkflowTypeAsync(SiteContext context, IEnumerable<ActivityRecord> activities, IEnumerable<Transition> transitions)
    {
        var workflowType = new WorkflowType
        {
            WorkflowTypeId = Guid.NewGuid().ToString("n"),
            Name = "Job workflow",
            IsEnabled = true,
            Activities = activities.ToList(),
            Transitions = transitions.ToList(),
        };

        await context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<IWorkflowTypeStore>().SaveAsync(workflowType));

        return workflowType.WorkflowTypeId;
    }
}
