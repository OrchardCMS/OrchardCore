using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Routing;
using OrchardCore.BackgroundTasks;
using OrchardCore.BackgroundTasks.Controllers;
using OrchardCore.BackgroundTasks.Models;
using OrchardCore.BackgroundTasks.Services;
using OrchardCore.BackgroundTasks.ViewModels;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Implementation;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Localization;
using OrchardCore.DisplayManagement.Shapes;
using OrchardCore.Documents;
using OrchardCore.Environment.Cache;
using OrchardCore.Environment.Shell;
using OrchardCore.Navigation;
using OrchardCore.Tests.Stubs;

namespace OrchardCore.Tests.Modules.OrchardCore.BackgroundTasks;

public class BackgroundTaskControllerTests
{
    private const string Tenant = "Default";

    private static readonly string _firstTaskName = typeof(FirstTestBackgroundTask).FullName;
    private static readonly string _secondTaskName = typeof(SecondTestBackgroundTask).FullName;

    [Fact]
    public async Task Run_IdleTask_QueuesRunAndRedirectsToReturnUrl()
    {
        var monitor = new Mock<IBackgroundTaskMonitor>();
        monitor
            .Setup(x => x.RequestRunAsync(Tenant, _firstTaskName))
            .ReturnsAsync(BackgroundTaskRunRequestResult.Queued);

        var notifier = new TestNotifier();
        var controller = CreateController(monitor.Object, notifier);

        var result = await controller.Run(_firstTaskName, "/Admin/BackgroundTasks/Details/Task");

        var redirectResult = Assert.IsType<LocalRedirectResult>(result);
        Assert.Equal("/Admin/BackgroundTasks/Details/Task", redirectResult.Url);
        monitor.Verify(x => x.RequestRunAsync(Tenant, _firstTaskName), Times.Once);

        var entry = Assert.Single(notifier.Entries);
        Assert.Equal(NotifyType.Success, entry.Type);
        Assert.Contains("First test task", entry.Message.Value);
    }

    [Fact]
    public async Task Run_ExternalReturnUrl_RedirectsToIndex()
    {
        var monitor = new Mock<IBackgroundTaskMonitor>();
        monitor
            .Setup(x => x.RequestRunAsync(Tenant, _firstTaskName))
            .ReturnsAsync(BackgroundTaskRunRequestResult.Queued);

        var controller = CreateController(monitor.Object, new TestNotifier());

        var result = await controller.Run(_firstTaskName, "https://example.com/");

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(BackgroundTaskController.Index), redirectResult.ActionName);
    }

    [Theory]
    [InlineData(BackgroundTaskRunRequestResult.AlreadyRunning, NotifyType.Warning)]
    [InlineData(BackgroundTaskRunRequestResult.AlreadyQueued, NotifyType.Information)]
    [InlineData(BackgroundTaskRunRequestResult.NotFound, NotifyType.Warning)]
    public async Task Run_TaskNotQueued_NotifiesWhy(BackgroundTaskRunRequestResult requestResult, NotifyType expectedType)
    {
        var monitor = new Mock<IBackgroundTaskMonitor>();
        monitor
            .Setup(x => x.RequestRunAsync(Tenant, _firstTaskName))
            .ReturnsAsync(requestResult);

        var notifier = new TestNotifier();
        var controller = CreateController(monitor.Object, notifier);

        await controller.Run(_firstTaskName, null);

        Assert.Equal(expectedType, Assert.Single(notifier.Entries).Type);
    }

    [Fact]
    public async Task Run_UnknownTask_ReturnsNotFound()
    {
        var monitor = new Mock<IBackgroundTaskMonitor>();
        var controller = CreateController(monitor.Object, new TestNotifier());

        var result = await controller.Run("Unknown.Task", null);

        Assert.IsType<NotFoundResult>(result);
        monitor.Verify(x => x.RequestRunAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Disable_RequiredTask_LeavesItEnabledAndNotifies()
    {
        var notifier = new TestNotifier();
        var controller = CreateController(monitor: null, notifier, additionalTasks: [new RequiredTestBackgroundTask()]);
        var name = typeof(RequiredTestBackgroundTask).FullName;

        await controller.Disable(name, null);
        await controller.IndexBulkActionPOST(new AdminIndexOptions { BulkAction = BackgroundTaskBulkAction.Disable }, [name]);
        var edit = await controller.Edit(name);

        Assert.IsType<RedirectToActionResult>(edit);
        Assert.Equal(3, notifier.Entries.Count(entry => entry.Type == NotifyType.Warning));

        var details = Assert.IsType<BackgroundTaskDetailsViewModel>(Assert.IsType<ViewResult>(await controller.Details(name)).Model);
        Assert.True(details.IsRequired);
        Assert.True(details.Enable);
    }

    [Fact]
    public async Task Run_WithoutMonitor_NotifiesError()
    {
        var notifier = new TestNotifier();
        var controller = CreateController(monitor: null, notifier);

        var result = await controller.Run(_firstTaskName, null);

        Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(NotifyType.Error, Assert.Single(notifier.Entries).Type);
    }

    [Fact]
    public async Task Run_Unauthorized_ReturnsForbid()
    {
        var monitor = new Mock<IBackgroundTaskMonitor>();
        var controller = CreateController(monitor.Object, new TestNotifier(), authorized: false);

        var result = await controller.Run(_firstTaskName, null);

        Assert.IsType<ForbidResult>(result);
        monitor.Verify(x => x.RequestRunAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task IndexBulkActionPOST_Run_QueuesSelectedTasks()
    {
        var monitor = new Mock<IBackgroundTaskMonitor>();
        monitor
            .Setup(x => x.RequestRunAsync(Tenant, It.IsAny<string>()))
            .ReturnsAsync(BackgroundTaskRunRequestResult.Queued);

        var notifier = new TestNotifier();
        var controller = CreateController(monitor.Object, notifier);

        var result = await controller.IndexBulkActionPOST(
            new AdminIndexOptions { BulkAction = BackgroundTaskBulkAction.Run },
            [_firstTaskName, _secondTaskName, "Unknown.Task"]);

        Assert.IsType<RedirectToActionResult>(result);
        monitor.Verify(x => x.RequestRunAsync(Tenant, _firstTaskName), Times.Once);
        monitor.Verify(x => x.RequestRunAsync(Tenant, _secondTaskName), Times.Once);
        monitor.Verify(x => x.RequestRunAsync(Tenant, "Unknown.Task"), Times.Never);
        var entry = Assert.Single(notifier.Entries);
        Assert.Equal(NotifyType.Success, entry.Type);
        Assert.Contains("2 tasks", entry.Message.Value);
    }

    [Fact]
    public async Task Index_Default_IncludesExecutionStates()
    {
        var firstState = new BackgroundTaskState { Name = _firstTaskName, Tenant = Tenant, Status = BackgroundTaskStatus.Running };
        var controller = CreateController(CreateMonitor(firstState).Object, new TestNotifier());

        var result = await controller.Index(new AdminIndexOptions(), new PagerParameters());

        var model = Assert.IsType<BackgroundTaskIndexViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.True(model.IsMonitored);
        Assert.Equal(2, model.Tasks.Count);
        Assert.Same(firstState, model.Tasks.Single(task => task.Name == _firstTaskName).State);
        Assert.Null(model.Tasks.Single(task => task.Name == _secondTaskName).State);
        Assert.Contains(model.Options.BulkActions, action => action.Value == nameof(BackgroundTaskBulkAction.Run));
    }

    [Fact]
    public async Task Index_FailedStatusFilter_ListsTasksWhoseLastRunFailed()
    {
        var monitor = CreateMonitor(
            new BackgroundTaskState
            {
                Name = _firstTaskName,
                Tenant = Tenant,
                LastRun = new BackgroundTaskRun { Result = BackgroundTaskRunResult.Failed, ErrorMessage = "Boom" },
            },
            new BackgroundTaskState
            {
                Name = _secondTaskName,
                Tenant = Tenant,
                LastRun = new BackgroundTaskRun { Result = BackgroundTaskRunResult.Succeeded },
            });

        var controller = CreateController(monitor.Object, new TestNotifier());

        var result = await controller.Index(new AdminIndexOptions { Status = "failed" }, new PagerParameters());

        var model = Assert.IsType<BackgroundTaskIndexViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal(_firstTaskName, Assert.Single(model.Tasks).Name);
    }

    [Fact]
    public async Task Index_RunningStatusFilter_ListsQueuedAndRunningTasks()
    {
        var monitor = CreateMonitor(
            new BackgroundTaskState { Name = _firstTaskName, Tenant = Tenant, Status = BackgroundTaskStatus.Queued },
            new BackgroundTaskState { Name = _secondTaskName, Tenant = Tenant, Status = BackgroundTaskStatus.Idle });

        var controller = CreateController(monitor.Object, new TestNotifier());

        var result = await controller.Index(new AdminIndexOptions { Status = "running" }, new PagerParameters());

        var model = Assert.IsType<BackgroundTaskIndexViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal(_firstTaskName, Assert.Single(model.Tasks).Name);
    }

    [Fact]
    public async Task IndexBulkActionPOST_RunWithDifferentOutcomes_NotifiesOncePerOutcome()
    {
        var monitor = new Mock<IBackgroundTaskMonitor>();
        monitor
            .Setup(x => x.RequestRunAsync(Tenant, _firstTaskName))
            .ReturnsAsync(BackgroundTaskRunRequestResult.Queued);
        monitor
            .Setup(x => x.RequestRunAsync(Tenant, _secondTaskName))
            .ReturnsAsync(BackgroundTaskRunRequestResult.AlreadyRunning);

        var notifier = new TestNotifier();
        var controller = CreateController(monitor.Object, notifier);

        await controller.IndexBulkActionPOST(
            new AdminIndexOptions { BulkAction = BackgroundTaskBulkAction.Run },
            [_firstTaskName, _secondTaskName]);

        Assert.Equal(2, notifier.Entries.Count);
        Assert.Contains(notifier.Entries, entry => entry.Type == NotifyType.Success && entry.Message.Value.Contains("First test task"));
        Assert.Contains(notifier.Entries, entry => entry.Type == NotifyType.Warning && entry.Message.Value.Contains("Second test task"));
    }

    [Fact]
    public async Task Index_RefreshRequest_ReturnsPartialView()
    {
        var controller = CreateController(CreateMonitor().Object, new TestNotifier());
        controller.Request.Headers["X-Background-Tasks-Refresh"] = "true";

        var result = await controller.Index(new AdminIndexOptions(), new PagerParameters());

        Assert.IsType<BackgroundTaskIndexViewModel>(Assert.IsType<PartialViewResult>(result).Model);
    }

    [Fact]
    public async Task Details_RefreshRequest_ReturnsPartialView()
    {
        var controller = CreateController(CreateMonitor().Object, new TestNotifier());
        controller.Request.Headers["X-Background-Tasks-Refresh"] = "true";

        var result = await controller.Details(_firstTaskName);

        Assert.IsType<BackgroundTaskDetailsViewModel>(Assert.IsType<PartialViewResult>(result).Model);
    }

    [Fact]
    public async Task Index_WithoutMonitor_HidesRunActions()
    {
        var controller = CreateController(monitor: null, new TestNotifier());

        var result = await controller.Index(new AdminIndexOptions(), new PagerParameters());

        var model = Assert.IsType<BackgroundTaskIndexViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.False(model.IsMonitored);
        Assert.All(model.Tasks, task => Assert.Null(task.State));
        Assert.DoesNotContain(model.Options.BulkActions, action => action.Value == nameof(BackgroundTaskBulkAction.Run));
        Assert.DoesNotContain(model.Options.Statuses, status => status.Value == "failed");
    }

    [Fact]
    public async Task Details_KnownTask_IncludesSettingsAndState()
    {
        var state = new BackgroundTaskState { Name = _firstTaskName, Tenant = Tenant, RunCount = 3 };
        var monitor = new Mock<IBackgroundTaskMonitor>();
        monitor
            .Setup(x => x.GetStateAsync(Tenant, _firstTaskName))
            .ReturnsAsync(state);

        var controller = CreateController(monitor.Object, new TestNotifier());

        var result = await controller.Details(_firstTaskName);

        var model = Assert.IsType<BackgroundTaskDetailsViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal(_firstTaskName, model.Name);
        Assert.Equal("First test task", model.Title);
        Assert.Equal("*/10 * * * *", model.Schedule);
        Assert.True(model.IsMonitored);
        Assert.Same(state, model.State);
    }

    [Fact]
    public async Task Details_UnknownTask_ReturnsNotFound()
    {
        var controller = CreateController(new Mock<IBackgroundTaskMonitor>().Object, new TestNotifier());

        var result = await controller.Details("Unknown.Task");

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task States_Default_ReturnsStatusOfTenantTasks()
    {
        var monitor = CreateMonitor(
            new BackgroundTaskState { Name = _firstTaskName, Tenant = Tenant, Status = BackgroundTaskStatus.Running, RunCount = 4 });

        var controller = CreateController(monitor.Object, new TestNotifier());

        var result = await controller.States();

        var json = JsonSerializer.SerializeToElement(Assert.IsType<JsonResult>(result).Value);
        var state = Assert.Single(json.EnumerateArray());
        Assert.Equal(_firstTaskName, state.GetProperty("Name").GetString());
        Assert.Equal("Running", state.GetProperty("Status").GetString());
        Assert.Equal(4, state.GetProperty("RunCount").GetInt64());
    }

    [Theory]
    [InlineData("not a cron expression")]
    [InlineData("")]
    [InlineData(null)]
    public async Task Edit_InvalidSchedule_ReturnsViewWithErrorAndKeepsSettings(string schedule)
    {
        var notifier = new TestNotifier();
        var controller = CreateController(CreateMonitor().Object, notifier);

        var result = await controller.Edit(new BackgroundTaskViewModel { Name = _firstTaskName, Schedule = schedule });

        Assert.IsType<ViewResult>(result);
        Assert.True(controller.ModelState.ContainsKey(nameof(BackgroundTaskViewModel.Schedule)));
        Assert.Empty(notifier.Entries);

        var model = Assert.IsType<BackgroundTaskDetailsViewModel>(Assert.IsType<ViewResult>(await controller.Details(_firstTaskName)).Model);
        Assert.Equal("*/10 * * * *", model.Schedule);
    }

    [Fact]
    public async Task Edit_ValidSchedule_TrimsAndStoresSchedule()
    {
        var controller = CreateController(CreateMonitor().Object, new TestNotifier());

        var result = await controller.Edit(new BackgroundTaskViewModel { Name = _firstTaskName, Schedule = " 0 0 * * * " });

        Assert.IsType<RedirectToActionResult>(result);

        var model = Assert.IsType<BackgroundTaskDetailsViewModel>(Assert.IsType<ViewResult>(await controller.Details(_firstTaskName)).Model);
        Assert.Equal("0 0 * * *", model.Schedule);
    }

    [Fact]
    public async Task Index_LocalizedTaskTitle_UsesLocalizedTitleForDisplaySearchAndSort()
    {
        var localizerFactory = CreateLocalizedFactory<FirstTestBackgroundTask>("First test task", "Zeta localisée");
        var controller = CreateController(
            CreateMonitor().Object,
            new TestNotifier(),
            localizerFactory: localizerFactory);

        var allResult = await controller.Index(new AdminIndexOptions(), new PagerParameters());
        var allModel = Assert.IsType<BackgroundTaskIndexViewModel>(Assert.IsType<ViewResult>(allResult).Model);
        Assert.Equal(["Second test task", "Zeta localisée"], allModel.Tasks.Select(task => task.Title));

        var filteredResult = await controller.Index(new AdminIndexOptions { Search = "localisée" }, new PagerParameters());
        var filteredModel = Assert.IsType<BackgroundTaskIndexViewModel>(Assert.IsType<ViewResult>(filteredResult).Model);
        var entry = Assert.Single(filteredModel.Tasks);
        Assert.Equal("Zeta localisée", entry.Title);
    }

    [Fact]
    public async Task Details_LocalizedTaskTitle_UsesLocalizedTitle()
    {
        var localizerFactory = CreateLocalizedFactory<FirstTestBackgroundTask>("First test task", "Première tâche");
        var controller = CreateController(
            CreateMonitor().Object,
            new TestNotifier(),
            localizerFactory: localizerFactory);

        var result = await controller.Details(_firstTaskName);

        var model = Assert.IsType<BackgroundTaskDetailsViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal("Première tâche", model.Title);
    }

    [Fact]
    public async Task Edit_LocalizedTaskTitle_UsesLocalizedTitleInViewModelAndKeepsUntranslatedTitleInSettings()
    {
        var document = new BackgroundTaskDocument();
        var localizerFactory = CreateLocalizedFactory<FirstTestBackgroundTask>("First test task", "Première tâche");
        var controller = CreateController(
            CreateMonitor().Object,
            new TestNotifier(),
            localizerFactory: localizerFactory,
            document: document);

        var getResult = await controller.Edit(_firstTaskName);
        var getModel = Assert.IsType<BackgroundTaskViewModel>(Assert.IsType<ViewResult>(getResult).Model);
        Assert.Equal("Première tâche", getModel.Title);

        var invalidResult = await controller.Edit(new BackgroundTaskViewModel { Name = _firstTaskName, Schedule = "invalid" });
        var invalidModel = Assert.IsType<BackgroundTaskViewModel>(Assert.IsType<ViewResult>(invalidResult).Model);
        Assert.Equal("Première tâche", invalidModel.Title);

        controller.ModelState.Clear();
        var validResult = await controller.Edit(new BackgroundTaskViewModel { Name = _firstTaskName, Schedule = "0 0 * * *" });
        Assert.IsType<RedirectToActionResult>(validResult);
        Assert.Equal("First test task", document.Settings[_firstTaskName].Title);
    }

    [Fact]
    public async Task Run_LocalizedTaskTitle_UsesLocalizedTitleInNotification()
    {
        var monitor = new Mock<IBackgroundTaskMonitor>();
        monitor
            .Setup(x => x.RequestRunAsync(Tenant, _firstTaskName))
            .ReturnsAsync(BackgroundTaskRunRequestResult.Queued);

        var notifier = new TestNotifier();
        var localizerFactory = CreateLocalizedFactory<FirstTestBackgroundTask>("First test task", "Première tâche");
        var controller = CreateController(
            monitor.Object,
            notifier,
            localizerFactory: localizerFactory);

        await controller.Run(_firstTaskName, null);

        var entry = Assert.Single(notifier.Entries);
        Assert.Contains("Première tâche", entry.Message.Value);
    }

    private static IStringLocalizerFactory CreateLocalizedFactory<TTask>(string sourceValue, string translatedValue)
    {
        var localizer = new Mock<IStringLocalizer>();
        localizer
            .Setup(x => x[sourceValue])
            .Returns(new LocalizedString(sourceValue, translatedValue));

        var factory = new Mock<IStringLocalizerFactory>();
        factory
            .Setup(x => x.Create(It.IsAny<Type>()))
            .Returns((Type type) => type == typeof(TTask) ? localizer.Object : new NullStringLocalizerFactory().Create(type));

        return factory.Object;
    }

    private static Mock<IBackgroundTaskMonitor> CreateMonitor(params BackgroundTaskState[] states)
    {
        var monitor = new Mock<IBackgroundTaskMonitor>();
        monitor
            .Setup(x => x.GetStatesAsync(Tenant))
            .ReturnsAsync(states);

        return monitor;
    }

    private static BackgroundTaskController CreateController(
        IBackgroundTaskMonitor monitor,
        INotifier notifier,
        bool authorized = true,
        IStringLocalizerFactory localizerFactory = null,
        BackgroundTaskDocument document = null,
        IEnumerable<IBackgroundTask> additionalTasks = null)
    {
        if (document is null)
        {
            document = new BackgroundTaskDocument();
            document.Settings[_firstTaskName] = new BackgroundTaskSettings
            {
                Name = _firstTaskName,
                Title = "First test task",
                Schedule = "*/10 * * * *",
            };
        }

        var documentManager = new Mock<IDocumentManager<BackgroundTaskDocument>>();
        documentManager
            .Setup(x => x.GetOrCreateImmutableAsync(It.IsAny<Func<Task<BackgroundTaskDocument>>>()))
            .ReturnsAsync(document);
        documentManager
            .Setup(x => x.GetOrCreateMutableAsync(It.IsAny<Func<Task<BackgroundTaskDocument>>>()))
            .ReturnsAsync(document);

        var authorizationService = new Mock<IAuthorizationService>();
        authorizationService
            .Setup(x => x.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<object>(), It.IsAny<IEnumerable<IAuthorizationRequirement>>()))
            .ReturnsAsync(authorized ? AuthorizationResult.Success() : AuthorizationResult.Failed());

        // Calls the default implementation of the generic overload, which calls the setup below.
        var shapeFactory = new Mock<IShapeFactory> { CallBase = true };
        shapeFactory
            .Setup(x => x.CreateAsync(
                It.IsAny<string>(),
                It.IsAny<Func<ValueTask<IShape>>>(),
                It.IsAny<Action<ShapeCreatingContext>>(),
                It.IsAny<Action<ShapeCreatedContext>>()))
            .Returns(() => ValueTask.FromResult<IShape>(new Shape()));

        var htmlLocalizer = new Mock<IHtmlLocalizer<BackgroundTaskController>>();
        htmlLocalizer
            .Setup(x => x[It.IsAny<string>()])
            .Returns((string name) => new LocalizedHtmlString(name, name));
        htmlLocalizer
            .Setup(x => x[It.IsAny<string>(), It.IsAny<object[]>()])
            .Returns((string name, object[] arguments) => new LocalizedHtmlString(name, string.Format(CultureInfo.InvariantCulture, name, arguments), false, arguments));

        var stringLocalizer = new Mock<IStringLocalizer<BackgroundTaskController>>();
        stringLocalizer
            .Setup(x => x[It.IsAny<string>()])
            .Returns((string name) => new LocalizedString(name, name));

        var urlHelper = new Mock<IUrlHelper>();
        urlHelper
            .Setup(x => x.IsLocalUrl(It.IsAny<string>()))
            .Returns((string url) => !string.IsNullOrEmpty(url) && url.StartsWith('/') && !url.StartsWith("//", StringComparison.Ordinal));

        return new BackgroundTaskController(
            authorizationService.Object,
            [new FirstTestBackgroundTask(), new SecondTestBackgroundTask(), .. additionalTasks ?? []],
            new BackgroundTaskManager(documentManager.Object, Mock.Of<ISignal>()),
            monitor is null ? [] : [monitor],
            new ShellSettings { Name = Tenant },
            new StaticOptionsMonitor<PagerOptions>(new PagerOptions()),
            shapeFactory.Object,
            Mock.Of<IDisplayManager<BackgroundTaskViewModel>>(),
            Mock.Of<IUpdateModelAccessor>(),
            htmlLocalizer.Object,
            stringLocalizer.Object,
            notifier,
            localizerFactory ?? new NullStringLocalizerFactory())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "admin")], "TestAuth")),
                },
            },
            Url = urlHelper.Object,
        };
    }

    [BackgroundTask(Schedule = "* * * * *")]
    private sealed class FirstTestBackgroundTask : IBackgroundTask
    {
        public static LocalizationSource Title { get; } = LocalizationSource.Create<FirstTestBackgroundTask>("First test task");

        public Task DoWorkAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    [BackgroundTask(Schedule = "0 0 * * *")]
    private sealed class SecondTestBackgroundTask : IBackgroundTask
    {
        public static LocalizationSource Title { get; } = LocalizationSource.Create<SecondTestBackgroundTask>("Second test task");

        public Task DoWorkAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    [BackgroundTask(Title = "Required test task", Schedule = "* * * * *", IsRequired = true)]
    private sealed class RequiredTestBackgroundTask : IBackgroundTask
    {
        public Task DoWorkAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class TestNotifier : INotifier
    {
        public List<Notification> Entries { get; } = [];

        public ValueTask AddAsync(NotifyType type, LocalizedHtmlString message)
        {
            Entries.Add(new Notification(type, message));

            return ValueTask.CompletedTask;
        }

        public IList<NotifyEntry> List()
            => Entries.Select(entry => new NotifyEntry { Type = entry.Type, Message = entry.Message }).ToList();
    }

    private sealed record Notification(NotifyType Type, LocalizedHtmlString Message);
}
