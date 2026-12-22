using System.Text;
using System.Text.Json.Nodes;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Builders;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Locking;
using OrchardCore.Locking.Distributed;
using OrchardCore.Recipes.Events;
using OrchardCore.Recipes.Models;
using OrchardCore.Recipes.Services;
using OrchardCore.Scripting;
using OrchardCore.Tests.Apis.Context;

namespace OrchardCore.Recipes;

public class RecipeExecutorTests
{
    [Theory]
    [InlineData("recipe1", "[locale en]You have successfully registered![/locale][locale fr]Vous vous êtes inscrit avec succès![/locale]")]
    [InlineData("recipe2", "[1js: valiables('now')]")]
    [InlineData("recipe3", "js: valiables('now')")]
    [InlineData("recipe4", "[locale en]This text contains a colon ':' symbol[/locale][locale fr]Ce texte contient un deux-points ':'[/locale]")]
    [InlineData("recipe5", "[sc text='some : text'/]")]
    public async Task Trim_ValidScriptExpression_Succeeds(string recipeName, string expected)
    {
        await (await CreateShellContext().CreateScopeAsync()).UsingAsync(async scope =>
        {
            // Arrange
            var shellHostMock = new Mock<IShellHost>();

            shellHostMock.Setup(h => h.GetScopeAsync(It.IsAny<ShellSettings>()))
                .Returns(GetScopeAsync);

            var recipeEventHandlers = new List<IRecipeEventHandler> { new RecipeEventHandler() };
            var loggerMock = new Mock<ILogger<RecipeExecutor>>();
            var localizerMock = new Mock<IStringLocalizer<RecipeExecutor>>();

            localizerMock.Setup(localizer => localizer[It.IsAny<string>()])
            .Returns((string name) => new LocalizedString(name, name));

            var recipeExecutor = new RecipeExecutor(
                shellHostMock.Object,
                scope.ShellContext.Settings,
                recipeEventHandlers,
                loggerMock.Object,
                localizerMock.Object);

            // Act
            var executionId = Guid.NewGuid().ToString("n");
            var recipeDescriptor = new RecipeDescriptor { RecipeFileInfo = GetRecipeFileInfo(recipeName) };
            await recipeExecutor.ExecuteAsync(executionId, recipeDescriptor, new Dictionary<string, object>(), CancellationToken.None);

            // Assert
            var recipeStep = (recipeEventHandlers.Single() as RecipeEventHandler).Context.Step;

            Assert.Equal(expected, recipeStep.SelectNode("data[0].TitlePart.Title").ToString());
        });
    }

    [Fact]
    public async Task ContentDefinitionStep_PartNameIsMissingRecipeExecutionException_Succeeds()
    {
        using var context = new BlogContext();
        await context.InitializeAsync();
        await context.UsingTenantScopeAsync(async scope =>
        {
            var recipeExecutor = scope.ServiceProvider.GetRequiredService<IRecipeExecutor>();
            // Act
            var executionId = Guid.NewGuid().ToString("n");
            var recipeDescriptor = new RecipeDescriptor { RecipeFileInfo = GetRecipeFileInfo("recipe6") };

            var exception = await Assert.ThrowsAsync<RecipeExecutionException>(async () =>
            {
                await recipeExecutor.ExecuteAsync(executionId, recipeDescriptor, new Dictionary<string, object>(), CancellationToken.None);
            });

            Assert.Contains("Unable to add content-part to the 'Message' content-type. The part name cannot be null or empty.", exception.StepResult.Errors);
        });
    }

    [Fact]
    public async Task ExecuteAsync_PassesTheCancellationTokenToScripts()
    {
        var scriptingManager = new TokenRecordingScriptingManager();

        var shellContext = new ShellContext
        {
            Settings = new ShellSettings().AsDefaultShell().AsRunning(),
            ServiceProvider = new ServiceCollection()
                .AddScripting()
                .AddSingleton<IScriptingManager>(scriptingManager)
                .AddSingleton<IDistributedLock, LocalLock>()
                .AddLogging()
                .BuildServiceProvider(),
        };

        await (await shellContext.CreateScopeAsync()).UsingAsync(async scope =>
        {
            var localizerMock = new Mock<IStringLocalizer<RecipeExecutor>>();
            localizerMock.Setup(localizer => localizer[It.IsAny<string>()])
                .Returns((string name) => new LocalizedString(name, name));

            var shellHostMock = new Mock<IShellHost>();
            shellHostMock.Setup(h => h.GetScopeAsync(It.IsAny<ShellSettings>()))
                .Returns(GetScopeAsync);

            var recipeExecutor = new RecipeExecutor(
                shellHostMock.Object,
                scope.ShellContext.Settings,
                [],
                new Mock<ILogger<RecipeExecutor>>().Object,
                localizerMock.Object);

            using var cancellationTokenSource = new CancellationTokenSource();

            var recipeDescriptor = new RecipeDescriptor { RecipeFileInfo = GetRecipeFileInfo("recipe3") };
            await recipeExecutor.ExecuteAsync(Guid.NewGuid().ToString("n"), recipeDescriptor, new Dictionary<string, object>(), cancellationTokenSource.Token);

            // The token bounds the whole recipe, so the scripts its steps contain have to be stopped by it as
            // well rather than only the gaps between the steps.
            Assert.NotEmpty(scriptingManager.CancellationTokens);
            Assert.All(scriptingManager.CancellationTokens, token => Assert.Equal(cancellationTokenSource.Token, token));
        });
    }

    [Theory]
    [InlineData("""{"steps":[{"name":"NoSuchStep"}]}""")]
    [InlineData("""{"steps":[{"Name":"NoName"}]}""")]
    [InlineData("""{"name":"NoSteps"}""")]
    public async Task ExecuteAsync_NothingToApply_SucceedsWithoutError(string recipe)
    {
        await (await CreateShellContext().CreateScopeAsync()).UsingAsync(async scope =>
        {
            var localizerMock = new Mock<IStringLocalizer<RecipeExecutor>>();
            localizerMock.Setup(localizer => localizer[It.IsAny<string>()])
                .Returns((string name) => new LocalizedString(name, name));
            var shellHostMock = new Mock<IShellHost>();
            shellHostMock.Setup(h => h.GetScopeAsync(It.IsAny<ShellSettings>()))
                .Returns(GetScopeAsync);
            var recipeExecutor = new RecipeExecutor(shellHostMock.Object, scope.ShellContext.Settings, [], new Mock<ILogger<RecipeExecutor>>().Object, localizerMock.Object);
            var fileInfo = new Mock<IFileInfo>();
            fileInfo.Setup(value => value.CreateReadStream()).Returns(() => new MemoryStream(Encoding.UTF8.GetBytes(recipe)));
            var executionId = Guid.NewGuid().ToString("n");

            var result = await recipeExecutor.ExecuteAsync(executionId, new RecipeDescriptor { RecipeFileInfo = fileInfo.Object }, new Dictionary<string, object>(), CancellationToken.None);

            Assert.Equal(executionId, result);
        });
    }

    [Theory]
    [InlineData("""{"steps":[1]}""")]
    [InlineData("""{"variables":[],"steps":[]}""")]
    public async Task ExecuteAsync_ValueThatIsNotAnObject_Fails(string recipe)
    {
        await (await CreateShellContext().CreateScopeAsync()).UsingAsync(async scope =>
        {
            var recipeExecutor = new RecipeExecutor(Mock.Of<IShellHost>(), scope.ShellContext.Settings, [], new Mock<ILogger<RecipeExecutor>>().Object, Mock.Of<IStringLocalizer<RecipeExecutor>>());
            var fileInfo = new Mock<IFileInfo>();
            fileInfo.Setup(value => value.CreateReadStream()).Returns(() => new MemoryStream(Encoding.UTF8.GetBytes(recipe)));

            await Assert.ThrowsAsync<InvalidOperationException>(() => recipeExecutor.ExecuteAsync(Guid.NewGuid().ToString("n"), new RecipeDescriptor { RecipeFileInfo = fileInfo.Object }, new Dictionary<string, object>(), CancellationToken.None));
        });
    }

    [Fact]
    public async Task ExecuteAsync_UnknownStep_LogsWarningAndSucceeds()
    {
        var handler = new RecordingStep();
        var descriptor = new RecipeDescriptor
        {
            Name = "FromDescriptor",
            RecipeFileInfo = new RecipeFile("Recipe.json", """
                {
                  "name": "FromFile",
                  "steps": [
                    { "name": "content" },
                    { "name": "NoSuchStep" }
                  ]
                }
                """),
        };

        var (executionId, warnings) = await ExecuteRecipeAsync(descriptor, handler);

        Assert.False(string.IsNullOrEmpty(executionId));
        Assert.Equal(1, handler.Executions);

        var warning = Assert.Single(warnings);
        Assert.Contains("NoSuchStep", warning, StringComparison.Ordinal);
        Assert.Contains("FromDescriptor", warning, StringComparison.Ordinal);
        Assert.DoesNotContain("FromFile", warning, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_DescriptorNameMissing_LogsFileName()
    {
        var descriptor = new RecipeDescriptor
        {
            RecipeFileInfo = new RecipeFile("imported.recipe.json", """
                {
                  "steps": [
                    { "name": "NoSuchStep" }
                  ]
                }
                """),
        };

        var (executionId, warnings) = await ExecuteRecipeAsync(descriptor, handler: null);

        Assert.False(string.IsNullOrEmpty(executionId));

        var warning = Assert.Single(warnings);
        Assert.Contains("NoSuchStep", warning, StringComparison.Ordinal);
        Assert.Contains("imported.recipe.json", warning, StringComparison.Ordinal);
    }

    private static async Task<(string ExecutionId, IReadOnlyList<string> Warnings)> ExecuteRecipeAsync(RecipeDescriptor recipeDescriptor, IRecipeStepHandler handler)
    {
        var services = new ServiceCollection()
            .AddScripting()
            .AddSingleton<IDistributedLock, LocalLock>()
            .AddLogging();

        if (handler != null)
        {
            services.AddSingleton(handler);
        }

        var shellContext = new ShellContext
        {
            Settings = new ShellSettings().AsDefaultShell().AsRunning(),
            ServiceProvider = services.BuildServiceProvider(),
        };

        var logger = new Mock<ILogger<RecipeExecutor>>();
        logger.Setup(log => log.IsEnabled(LogLevel.Warning)).Returns(true);

        var localizer = new Mock<IStringLocalizer<RecipeExecutor>>();
        localizer.Setup(localizer => localizer[It.IsAny<string>()])
            .Returns((string name) => new LocalizedString(name, name));

        var shellHost = new Mock<IShellHost>();
        shellHost.Setup(host => host.GetScopeAsync(It.IsAny<ShellSettings>()))
            .Returns(GetScopeAsync);

        string executionId = null;
        await (await shellContext.CreateScopeAsync()).UsingAsync(async scope =>
        {
            var recipeExecutor = new RecipeExecutor(
                shellHost.Object,
                scope.ShellContext.Settings,
                [],
                logger.Object,
                localizer.Object);

            executionId = await recipeExecutor.ExecuteAsync(Guid.NewGuid().ToString("n"), recipeDescriptor, new Dictionary<string, object>(), CancellationToken.None);
        });

        var warnings = logger.Invocations
            .Where(call => call.Method.Name == nameof(ILogger.Log) && (LogLevel)call.Arguments[0] == LogLevel.Warning)
            .Select(call => call.Arguments[2].ToString())
            .ToList();

        return (executionId, warnings);
    }

    private static Task<ShellScope> GetScopeAsync() => ShellScope.Context.CreateScopeAsync();

    private static ShellContext CreateShellContext() => new()
    {
        Settings = new ShellSettings().AsDefaultShell().AsRunning(),
        ServiceProvider = CreateServiceProvider(),
    };

    private static ServiceProvider CreateServiceProvider() => new ServiceCollection()
        .AddScripting()
        .AddSingleton<IDistributedLock, LocalLock>()
        .AddLogging()
        .BuildServiceProvider();

    private IFileInfo GetRecipeFileInfo(string recipeName)
    {
        var assembly = GetType().Assembly;
        var path = $"Recipes.RecipeFiles.{recipeName}.json";

        return new EmbeddedFileProvider(assembly).GetFileInfo(path);
    }

    private sealed class RecordingStep : NamedRecipeStepHandler
    {
        public RecordingStep()
            : base("content")
        {
        }

        public int Executions { get; private set; }

        protected override Task HandleAsync(RecipeExecutionContext context)
        {
            Executions++;

            return Task.CompletedTask;
        }
    }

    private sealed class RecipeFile : IFileInfo
    {
        private readonly byte[] _content;

        public RecipeFile(string name, string content)
        {
            Name = name;
            _content = Encoding.UTF8.GetBytes(content);
        }

        public bool Exists => true;

        public long Length => _content.Length;

        public string PhysicalPath => null;

        public string Name { get; }

        public DateTimeOffset LastModified => DateTimeOffset.MinValue;

        public bool IsDirectory => false;

        public Stream CreateReadStream() => new MemoryStream(_content);
    }

    private sealed class TokenRecordingScriptingManager : IScriptingManager
    {
        public List<CancellationToken> CancellationTokens { get; } = [];

        public IReadOnlyList<IGlobalMethodProvider> GlobalMethodProviders { get; } = [];

        public IScriptingEngine GetScriptingEngine(string prefix) => null;

        public object Evaluate(string directive, IFileProvider fileProvider, string basePath, IEnumerable<IGlobalMethodProvider> scopedMethodProviders)
            => throw new NotSupportedException();

        public Task<object> EvaluateAsync(string directive, IFileProvider fileProvider, string basePath, IEnumerable<IGlobalMethodProvider> scopedMethodProviders, CancellationToken cancellationToken = default)
        {
            CancellationTokens.Add(cancellationToken);

            return Task.FromResult<object>("value");
        }
    }

    private sealed class RecipeEventHandler : IRecipeEventHandler
    {
        public RecipeExecutionContext Context { get; private set; }

        public Task RecipeStepExecutedAsync(RecipeExecutionContext context)
        {
            if (string.Equals(context.Name, "Content", StringComparison.OrdinalIgnoreCase))
            {
                Context = context;
            }

            return Task.CompletedTask;
        }

        public Task ExecutionFailedAsync(string executionId, RecipeDescriptor descriptor) => Task.CompletedTask;

        public Task RecipeExecutedAsync(string executionId, RecipeDescriptor descriptor) => Task.CompletedTask;

        public Task RecipeExecutingAsync(string executionId, RecipeDescriptor descriptor) => Task.CompletedTask;

        public Task RecipeStepExecutingAsync(RecipeExecutionContext context) => Task.CompletedTask;
    }
}
