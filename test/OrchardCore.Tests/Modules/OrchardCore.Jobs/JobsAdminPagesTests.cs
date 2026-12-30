using System.Diagnostics;
using System.Globalization;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using OrchardCore.Admin;
using OrchardCore.Environment.Shell;
using OrchardCore.Jobs;
using OrchardCore.Jobs.Models;
using OrchardCore.Security.Permissions;
using OrchardCore.Tests.Apis.Context;
using OrchardCore.Tests.Modules.OrchardCore.DataPipelines;

namespace OrchardCore.Tests.Modules.OrchardCore.Jobs;

public sealed class JobsAdminPagesTests
{
    [Fact]
    public async Task AdminPages_Render_WithTheirBreadcrumbs()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var succeeded = await RunAsync(context, new TestJobParameters { Key = Guid.NewGuid().ToString("n"), Children = 1 }, "Succeeded run");
        var failed = await RunAsync(context, new TestJobParameters { Key = Guid.NewGuid().ToString("n"), FailCount = 1 }, "Failed run");

        string[] paths =
        [
            "Admin/Jobs/Runs",
            "Admin/Jobs/Runs?Options.Status=Active",
            $"Admin/Jobs/Runs?Options.Status=Failed&Options.JobName={TestJob.Name}",
            $"Admin/Jobs/Runs/Details/{succeeded.RunId}",
            $"Admin/Jobs/Runs/Details/{failed.RunId}",
            "Admin/Jobs",
            $"Admin/Jobs/RunWith/{TestJob.DeclaredScheduleName}",
            "Admin/Jobs/Schedules",
            "Admin/Jobs/Schedules/Create",
            $"Admin/Jobs/Schedules/Edit/{TestJob.DeclaredScheduleName}",
        ];

        foreach (var path in paths)
        {
            // Act
            using var document = await GetPageAsync(context, path);

            // Assert
            Assert.True(document.QuerySelectorAll("breadcrumb, breadcrumb-item, admin-list, admin-list-column").Length == 0, $"A tag helper of {path} isn't rendered.");
            Assert.NotNull(document.QuerySelector("h1.oc-breadcrumb-title"));
        }
    }

    [Fact]
    public async Task RunsPage_Runs_ShowsThemWithTheirStatus()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var succeeded = await RunAsync(context, new TestJobParameters { Key = Guid.NewGuid().ToString("n") }, "Succeeded run");
        var failed = await RunAsync(context, new TestJobParameters { Key = Guid.NewGuid().ToString("n"), FailCount = 1 }, "Failed run");

        // Act
        using var all = await GetPageAsync(context, "Admin/Jobs/Runs");
        using var onlyFailed = await GetPageAsync(context, "Admin/Jobs/Runs?Options.Status=Failed");

        // Assert
        var succeededRow = all.QuerySelector($"[data-job-run-id='{succeeded.RunId}']");
        var failedRow = all.QuerySelector($"[data-job-run-id='{failed.RunId}']");

        Assert.NotNull(succeededRow);
        Assert.NotNull(failedRow);
        Assert.Contains("Succeeded run", succeededRow.TextContent, StringComparison.Ordinal);
        Assert.NotNull(succeededRow.QuerySelector("[data-job-run-status='Succeeded']"));
        Assert.NotNull(failedRow.QuerySelector("[data-job-run-status='Failed']"));
        Assert.Contains("Test failure 1", failedRow.TextContent, StringComparison.Ordinal);
        Assert.Equal("false", succeededRow.GetAttribute("data-job-run-active"));

        Assert.Null(onlyFailed.QuerySelector($"[data-job-run-id='{succeeded.RunId}']"));
        Assert.NotNull(onlyFailed.QuerySelector($"[data-job-run-id='{failed.RunId}']"));
    }

    [Fact]
    public async Task DetailsPage_RunWithChildren_ShowsItsLogAndItsChildRuns()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var run = await RunAsync(context, new TestJobParameters { Key = Guid.NewGuid().ToString("n"), Children = 2 }, "Parent");

        // Act
        using var document = await GetPageAsync(context, $"Admin/Jobs/Runs/Details/{run.RunId}");

        // Assert
        var text = document.Body.TextContent;
        Assert.Contains("Execution 1", text, StringComparison.Ordinal);
        Assert.Contains("Child runs", text, StringComparison.Ordinal);
        Assert.Equal(2, document.QuerySelectorAll("table a[href*='/Jobs/Runs/Details/']").Length);
        Assert.Contains(run.NodeId, text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task States_KnownRuns_ReturnsTheirSignature()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var run = await RunAsync(context, new TestJobParameters { Key = Guid.NewGuid().ToString("n") }, "Polled");

        // Act
        using var response = await context.Client.GetAsync($"Admin/Jobs/Runs/States?runIds={run.RunId}&runIds=unknown", TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();

        using var json = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        // Assert
        var state = Assert.Single(json.RootElement.GetProperty("runs").EnumerateArray());
        Assert.Equal(run.RunId, state.GetProperty("runId").GetString());
        Assert.False(state.GetProperty("isActive").GetBoolean());
        Assert.StartsWith("Succeeded|1|100|", state.GetProperty("signature").GetString(), StringComparison.Ordinal);
        Assert.False(string.IsNullOrEmpty(json.RootElement.GetProperty("latest").GetString()));
    }

    [Fact]
    public async Task JobsPage_RegisteredJobs_ListsThemWithTheirSchedule()
    {
        // Arrange
        using var context = await CreateContextAsync();

        // Act
        using var document = await GetPageAsync(context, "Admin/Jobs");

        // Assert
        var text = document.Body.TextContent;
        Assert.Contains(TestJob.Name, text, StringComparison.Ordinal);
        Assert.Contains(TestJob.DeclaredScheduleName, text, StringComparison.Ordinal);
        Assert.Contains("0 0 1 1 *", text, StringComparison.Ordinal);

        // Only a job that declares a schedule, or allows it, can be run from the admin.
        Assert.NotNull(document.QuerySelector($"a[href*='/Jobs/Run/{TestJob.DeclaredScheduleName}']"));
        Assert.Null(document.QuerySelector($"a[href*='/Jobs/Run/{TestJob.Name}?']"));
    }

    [Fact]
    public async Task ListPages_RunThatEnded_ShowTheDateOfTheRunInTheTooltipAndLinkToTheRun()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var run = await RunAsync(context, new TestJobParameters { Key = Guid.NewGuid().ToString("n") }, "Tooltip", TestJob.TransientManualName);
        var schedule = await CreateScheduleAsync(context, run.RunId);

        // Act
        using var runs = await GetPageAsync(context, "Admin/Jobs/Runs");
        using var jobs = await GetPageAsync(context, $"Admin/Jobs?search={TestJob.TransientManualName}");
        using var schedules = await GetPageAsync(context, "Admin/Jobs/Schedules");

        // Assert: the date shapes render an element, which would end the attribute it is written in.
        Assert.All([runs, jobs, schedules], document =>
        {
            Assert.DoesNotContain(document.QuerySelectorAll("[title]"), element => element.GetAttribute("title").Contains('<', StringComparison.Ordinal));
            Assert.DoesNotContain("\">", document.Body.TextContent, StringComparison.Ordinal);
        });

        var runBadge = runs.QuerySelector($"[data-job-run-id='{run.RunId}'] .badge > time")?.ParentElement;
        var jobLink = jobs.QuerySelector($"a.badge[href*='/Jobs/Runs/Details/{run.RunId}']");
        var scheduleLink = GetScheduleRow(schedules, schedule).QuerySelector($"a.badge[href*='/Jobs/Runs/Details/{run.RunId}']");

        Assert.All([runBadge, jobLink, scheduleLink], element =>
        {
            Assert.NotNull(element);
            Assert.True(DateTime.TryParse(element.GetAttribute("title"), CultureInfo.InvariantCulture, out _), $"The tooltip '{element.GetAttribute("title")}' isn't a date.");
        });
    }

    [Fact]
    public async Task JobsPage_JobNotKeepingSucceededRunsThatSucceededAfterAFailure_ShowsThatItSucceeded()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var failed = await RunAsync(context, new TestJobParameters { Key = Guid.NewGuid().ToString("n"), FailCount = 1 }, "Failed", TestJob.TransientManualName);
        var succeeded = await RunAsync(context, new TestJobParameters { Key = Guid.NewGuid().ToString("n") }, "Succeeded", TestJob.TransientManualName);

        // Act
        using var document = await GetPageAsync(context, $"Admin/Jobs?search={TestJob.TransientManualName}");

        // Assert
        Assert.NotNull(document.QuerySelector($"a.badge[href*='/Jobs/Runs/Details/{succeeded.RunId}']"));
        Assert.Null(document.QuerySelector($"a.badge[href*='/Jobs/Runs/Details/{failed.RunId}']"));
        Assert.NotNull(document.QuerySelector("[data-job-run-status='Succeeded']"));
        Assert.Null(document.QuerySelector("[data-job-run-status='Failed']"));
    }

    [Fact]
    public async Task SchedulesPage_RunThatDoesNotExistAnymore_ShowsWhenItRanWithoutALink()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var schedule = await CreateScheduleAsync(context, "deletedrun");

        // Act
        using var document = await GetPageAsync(context, "Admin/Jobs/Schedules");

        // Assert
        var row = GetScheduleRow(document, schedule);

        Assert.DoesNotContain("/Jobs/Runs/Details/", row.InnerHtml, StringComparison.Ordinal);
        Assert.Null(row.QuerySelector("a.badge[href]"));
        Assert.Contains("Last run", row.TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("Never", row.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RunWithPage_Job_ShowsItsTitleAsAFieldNotInThePageTitle()
    {
        // Arrange
        using var context = await CreateContextAsync();

        // Act
        using var document = await GetPageAsync(context, $"Admin/Jobs/RunWith/{TestJob.ManualName}");

        // Assert
        Assert.Equal("Run with parameters", document.QuerySelector("h1.oc-breadcrumb-title").TextContent.Trim());
        Assert.Equal(TestJob.ManualName, document.QuerySelector("input#JobTitle").GetAttribute("value"));
    }

    [Fact]
    public async Task SchedulesPage_ScheduleWithoutName_ShowsItsJobOnce()
    {
        // Arrange
        using var context = await CreateContextAsync();

        // Act
        using var document = await GetPageAsync(context, "Admin/Jobs/Schedules");

        // Assert
        var row = document.QuerySelector($"a[href*='/Jobs/Schedules/Edit/{TestJob.DeclaredScheduleName}']")?.Closest("li");

        Assert.NotNull(row);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(row.TextContent, TestJob.DeclaredScheduleName));
    }

    [Fact]
    public async Task SchedulesPage_Schedule_DescribesItsCronExpression()
    {
        // Arrange
        using var context = await CreateContextAsync();

        // Act
        using var schedules = await GetPageAsync(context, "Admin/Jobs/Schedules");
        using var jobs = await GetPageAsync(context, "Admin/Jobs");

        // Assert
        var row = schedules.QuerySelector($"a[href*='/Jobs/Schedules/Edit/{TestJob.DeclaredScheduleName}']")?.Closest("li");

        Assert.NotNull(row);
        Assert.Equal("0 0 1 1 *", row.QuerySelector(".cron-expression code").TextContent);
        Assert.Contains("January", row.QuerySelector(".cron-expression-description").TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("(", row.QuerySelector(".cron-expression-description").TextContent, StringComparison.Ordinal);

        // The same clock time is another instant in another time zone, which the tooltip tells.
        Assert.Contains("time zone of the site", row.QuerySelector(".cron-expression").GetAttribute("title"), StringComparison.Ordinal);
        Assert.False(string.IsNullOrEmpty(row.QuerySelector(".cron-expression").GetAttribute("data-cron-time-zone")));
        Assert.DoesNotContain("{0}", row.QuerySelector(".cron-expression").GetAttribute("title"), StringComparison.Ordinal);

        // The list of jobs has no room for the description, which is the tooltip of the expression.
        Assert.Contains(jobs.QuerySelectorAll(".cron-expression"), expression =>
            expression.QuerySelector("code").TextContent == "0 0 1 1 *"
            && expression.GetAttribute("title").Contains("January", StringComparison.Ordinal)
            && expression.GetAttribute("title").Contains("time zone of the site", StringComparison.Ordinal)
            && expression.QuerySelector(".cron-expression-description") is null);
    }

    [Fact]
    public async Task SchedulesPage_ScheduleWithATimeZone_ShowsIt()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var schedule = new JobSchedule { Name = "Paris", JobName = TestJob.ManualName, Cron = "0 3 * * *", TimeZoneId = "Europe/Paris" };

        await context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<IJobScheduleManager>().SaveAsync(schedule));

        // Act
        using var schedules = await GetPageAsync(context, "Admin/Jobs/Schedules");
        using var edit = await GetPageAsync(context, $"Admin/Jobs/Schedules/Edit/{schedule.ScheduleId}");

        // Assert
        var row = schedules.QuerySelector($"a[href*='/Jobs/Schedules/Edit/{schedule.ScheduleId}']")?.Closest("li");

        Assert.NotNull(row);
        Assert.Equal("Europe/Paris", row.QuerySelector(".cron-expression").GetAttribute("data-cron-time-zone"));
        Assert.Equal("In the Europe/Paris time zone", row.QuerySelector(".cron-expression").GetAttribute("title"));

        // The description tells the time zone, as it is not the one of the site: winter or summer time.
        Assert.Matches(@"\((CET|CEST)\)$", row.QuerySelector(".cron-expression-description").TextContent.Trim());

        Assert.Equal("Europe/Paris", edit.QuerySelector("select#TimeZoneId option[selected]").GetAttribute("value"));
    }

    [Fact]
    public async Task EditSchedulePage_Schedule_EditsItsCronExpressionWithTheSharedEditor()
    {
        // Arrange
        using var context = await CreateContextAsync();

        // The schedule a job declares is created when the schedules are listed.
        using var schedules = await GetPageAsync(context, "Admin/Jobs/Schedules");

        // Act
        using var document = await GetPageAsync(context, $"Admin/Jobs/Schedules/Edit/{TestJob.DeclaredScheduleName}");

        // Assert
        var editor = document.QuerySelector("[data-cron-editor]");

        Assert.NotNull(editor);
        Assert.Equal("0 0 1 1 *", editor.QuerySelector("input#Cron[name='Cron'][data-cron-input]").GetAttribute("value"));
        Assert.Contains("January", editor.QuerySelector("[data-cron-description]").TextContent, StringComparison.Ordinal);
        Assert.EndsWith("/Admin/CronExpression/Describe", editor.GetAttribute("data-cron-describe-url"), StringComparison.Ordinal);
        Assert.Equal("false", editor.GetAttribute("data-cron-utc"));

        // The time zone of the site is the first choice, which the schedule follows, and it can be selected as any
        // other one. The next occurrences follow the selection.
        var timeZones = document.QuerySelectorAll("select#TimeZoneId option");

        Assert.Equal("TimeZoneId", editor.GetAttribute("data-cron-time-zone-input"));
        Assert.Equal(string.Empty, timeZones[0].GetAttribute("value"));
        Assert.StartsWith("Time zone of the site, currently ", timeZones[0].TextContent, StringComparison.Ordinal);

        // No other time zone is selected, so the first one is.
        Assert.Null(document.QuerySelector("select#TimeZoneId option[selected]"));
        Assert.Contains(timeZones, option => option.GetAttribute("value") == "Europe/Paris");
        Assert.NotNull(editor.QuerySelector("a[data-cron-guru][href^='https://crontab.guru/']"));

        // The schedule the job declares is offered after the common ones.
        var presets = editor.QuerySelectorAll("[data-cron-preset]").Select(preset => preset.GetAttribute("data-cron-preset")).ToArray();

        Assert.Contains("* * * * *", presets);
        Assert.Equal("0 0 1 1 *", presets[^1]);
        Assert.Contains(document.Scripts, script => script.Source?.Contains("cron-expression-editor", StringComparison.Ordinal) == true);
    }

    [Fact]
    public async Task DetailsPage_FailedRun_ShowsTheExceptionToThoseWhoManageJobs()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var failed = await RunAsync(context, new TestJobParameters { Key = Guid.NewGuid().ToString("n"), FailCount = 1 }, "Failed run");

        // Act
        using var document = await GetPageAsync(context, $"Admin/Jobs/Runs/Details/{failed.RunId}");

        // Assert
        Assert.Contains(nameof(InvalidOperationException), document.QuerySelector(".job-run-details details pre").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DetailsPage_UserWhoOnlyViewsTheJobs_HidesWhatTheRunHolds()
    {
        // Arrange
        using var context = await CreateContextAsync([AdminPermissions.AccessAdminPanel, JobsPermissions.ViewJobs]);
        var run = await RunAsync(context, new TestJobParameters { Key = Guid.NewGuid().ToString("n") }, "Viewed");

        // Act
        using var document = await GetPageAsync(context, $"Admin/Jobs/Runs/Details/{run.RunId}");

        // Assert
        Assert.NotNull(document.QuerySelector("[data-job-run-status='Succeeded']"));
        Assert.DoesNotContain("Execution 1", document.Body.TextContent, StringComparison.Ordinal);
        Assert.Empty(document.QuerySelectorAll(".job-run-details pre"));
        Assert.Null(document.QuerySelector("a[href*='/Jobs/Runs/Delete/']"));
    }

    [Fact]
    public async Task DetailsPage_UserWithoutPermissionToView_IsForbidden()
    {
        // Arrange
        using var context = await CreateContextAsync([AdminPermissions.AccessAdminPanel]);
        var run = await RunAsync(context, new TestJobParameters { Key = Guid.NewGuid().ToString("n") }, "Hidden");

        // Act
        using var response = await context.Client.GetAsync($"Admin/Jobs/Runs/Details/{run.RunId}", TestContext.Current.CancellationToken);

        // Assert
        Assert.False(response.IsSuccessStatusCode);
    }

    [Fact]
    public async Task AdminPages_JobWithItsOwnPermission_NeedIt()
    {
        // Arrange
        using var context = await CreateContextAsync([AdminPermissions.AccessAdminPanel, JobsPermissions.ManageJobs]);
        var schedule = new JobSchedule { Name = "Restricted", JobName = TestJob.RestrictedName, Cron = "0 3 * * *" };
        await context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<IJobScheduleManager>().SaveAsync(schedule));

        var run = await RunAsync(context, new TestJobParameters { Key = Guid.NewGuid().ToString("n") }, "Restricted run", TestJob.RestrictedName);
        var other = await RunAsync(context, new TestJobParameters { Key = Guid.NewGuid().ToString("n") }, "Other run", TestJob.ManualName);

        // Act
        using var create = await context.Client.GetAsync($"Admin/Jobs/Schedules/Create?jobName={TestJob.RestrictedName}", TestContext.Current.CancellationToken);
        using var edit = await context.Client.GetAsync($"Admin/Jobs/Schedules/Edit/{schedule.ScheduleId}", TestContext.Current.CancellationToken);
        using var createOther = await GetPageAsync(context, "Admin/Jobs/Schedules/Create");
        using var schedules = await GetPageAsync(context, "Admin/Jobs/Schedules");
        using var runs = await GetPageAsync(context, "Admin/Jobs/Runs");
        using var details = await GetPageAsync(context, $"Admin/Jobs/Runs/Details/{run.RunId}");

        // Assert
        Assert.False(create.IsSuccessStatusCode);
        Assert.False(edit.IsSuccessStatusCode);

        var jobs = createOther.QuerySelectorAll("select#JobName option").Select(option => option.GetAttribute("value")).ToArray();
        Assert.Contains(TestJob.ManualName, jobs);
        Assert.DoesNotContain(TestJob.RestrictedName, jobs);

        Assert.Null(schedules.QuerySelector($"a[href*='/Jobs/Schedules/Edit/{schedule.ScheduleId}']"));
        Assert.Null(runs.QuerySelector($"a[href*='/Jobs/Runs/Delete/{run.RunId}']"));
        Assert.NotNull(runs.QuerySelector($"a[href*='/Jobs/Runs/Delete/{other.RunId}']"));
        Assert.Empty(details.QuerySelectorAll(".job-run-details pre"));
    }

    [Fact]
    public async Task EditorPages_Fields_AreInCards()
    {
        // Arrange
        using var context = await CreateContextAsync();

        // Act
        using var schedule = await GetPageAsync(context, "Admin/Jobs/Schedules/Create");
        using var run = await GetPageAsync(context, $"Admin/Jobs/RunWith/{TestJob.ManualName}");

        // Assert
        Assert.Equal(["Job", "Schedule"], schedule.QuerySelectorAll(".ocat-card-title").Select(title => title.TextContent.Trim()));
        Assert.NotNull(schedule.QuerySelector(".ocat-card select[name='TimeZoneId']"));
        Assert.Equal("Run", Assert.Single(run.QuerySelectorAll(".ocat-card-title")).TextContent.Trim());
        Assert.NotNull(run.QuerySelector(".ocat-card textarea[name='Parameters']"));
    }

    [Fact]
    public async Task CreateSchedule_PostedForm_ValidatesAndSavesIt()
    {
        // Arrange
        using var context = await CreateContextAsync();

        // Act
        using var invalid = await PostAsync("not a cron");
        using var invalidPage = new HtmlParser().ParseDocument(await invalid.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        using var valid = await PostAsync("15 4 * * *");

        // Assert
        Assert.Contains("not a valid cron expression", invalidPage.Body.TextContent, StringComparison.Ordinal);
        Assert.Equal("not a cron", invalidPage.QuerySelector("input#Cron").GetAttribute("value"));
        Assert.Equal("Posted", invalidPage.QuerySelector("input#Name").GetAttribute("value"));

        IReadOnlyList<JobSchedule> schedules = [];
        await context.UsingTenantScopeAsync(async scope => schedules = await scope.ServiceProvider.GetRequiredService<IJobScheduleManager>().ListAsync());

        var saved = Assert.Single(schedules, schedule => schedule.Name == "Posted");
        Assert.Equal("15 4 * * *", saved.Cron);
        Assert.Equal("Europe/Paris", saved.TimeZoneId);
        Assert.Equal(TestJob.ManualName, saved.JobName);
        Assert.False(saved.IsEnabled);
        Assert.Equal("a", saved.Parameters["Key"]?.GetValue<string>());

        async Task<HttpResponseMessage> PostAsync(string cron)
        {
            using var response = await context.Client.GetAsync("Admin/Jobs/Schedules/Create", TestContext.Current.CancellationToken);
            using var page = new HtmlParser().ParseDocument(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            using var request = new HttpRequestMessage(HttpMethod.Post, "Admin/Jobs/Schedules/Create");

            request.Headers.Add("Cookie", string.Join("; ", response.Headers.GetValues("Set-Cookie").Select(cookie => cookie.Split(';')[0])));
            request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = page.QuerySelector("input[name='__RequestVerificationToken']").GetAttribute("value"),
                ["JobName"] = TestJob.ManualName,
                ["Name"] = "Posted",
                ["Cron"] = cron,
                ["TimeZoneId"] = "Europe/Paris",
                ["IsEnabled"] = "false",
                ["Parameters"] = """{ "Key": "a" }""",
            });

            return await context.Client.SendAsync(request, TestContext.Current.CancellationToken);
        }
    }

    private static async Task<JobRun> RunAsync(SiteContext context, TestJobParameters parameters, string title, string jobName = TestJob.Name)
    {
        string runId = null;

        await context.UsingTenantScopeAsync(async scope =>
        {
            runId = (await scope.ServiceProvider.GetRequiredService<IJobManager>().EnqueueAsync(jobName, parameters, request => request.Title = title)).RunId;
        });

        var stopwatch = Stopwatch.StartNew();
        JobRun run = null;

        while (stopwatch.Elapsed < TimeSpan.FromSeconds(90))
        {
            await context.UsingTenantScopeAsync(async scope => run = await scope.ServiceProvider.GetRequiredService<IJobManager>().GetAsync(runId));

            if (run?.IsCompleted == true)
            {
                return run;
            }

            await Task.Delay(100);
        }

        throw new TimeoutException($"The run didn't end; its status is {run?.Status}.");
    }

    // Creates a schedule whose last occurrence queued a run.
    private static async Task<JobSchedule> CreateScheduleAsync(SiteContext context, string lastRunId)
    {
        var schedule = new JobSchedule
        {
            Name = "Nightly",
            JobName = TestJob.TransientManualName,
            Cron = "0 3 * * *",
            LastOccurrenceUtc = DateTime.UtcNow.AddMinutes(-5),
            LastRunId = lastRunId,
        };

        await context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<IJobScheduleManager>().SaveAsync(schedule));

        return schedule;
    }

    private static IElement GetScheduleRow(IDocument document, JobSchedule schedule)
    {
        var row = document.QuerySelector($"a[href*='/Jobs/Schedules/Edit/{schedule.ScheduleId}']")?.Closest("li");

        Assert.NotNull(row);

        return row;
    }

    private static async Task<IDocument> GetPageAsync(SiteContext context, string path)
    {
        using var response = await context.Client.GetAsync(path, TestContext.Current.CancellationToken);

        Assert.True(response.IsSuccessStatusCode, $"{path} returned {(int)response.StatusCode}.");

        return new HtmlParser().ParseDocument(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    private static async Task<SiteContext> CreateContextAsync(Permission[] permissions = null)
    {
        var context = new SiteContext();

        if (permissions is not null)
        {
            context.PermissionsContext = new PermissionsContext { UsePermissionsContext = true, AuthorizedPermissions = permissions };
        }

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
