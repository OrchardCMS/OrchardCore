using System.Text.Json.Nodes;
using OrchardCore.Admin;
using OrchardCore.DisplayManagement.Events;
using OrchardCore.DisplayManagement.Extensions;
using OrchardCore.DisplayManagement.Manifest;
using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Extensions.Manifests;
using OrchardCore.Modules;
using OrchardCore.Recipes.Models;
using OrchardCore.Tests.Stubs;
using OrchardCore.Themes.Recipes;
using OrchardCore.Themes.Services;

namespace OrchardCore.Tests.Modules.OrchardCore.Themes;

public class ThemesStepTests
{
    private readonly Mock<ISiteThemeService> _siteThemeService = new();
    private readonly Mock<IAdminThemeService> _adminThemeService = new();
    private readonly Mock<IExtensionManager> _extensionManager = new();
    private readonly Mock<ILogger<ThemesStep>> _logger = new();

    public ThemesStepTests()
    {
        _logger.Setup(logger => logger.IsEnabled(LogLevel.Warning)).Returns(true);
        _extensionManager
            .Setup(manager => manager.GetExtension(It.IsAny<string>()))
            .Returns((string themeId) => new NotFoundExtensionInfo(themeId));
        _siteThemeService
            .Setup(service => service.SetSiteThemeAsync(It.IsAny<string>()))
            .Returns(Task.CompletedTask);
        _adminThemeService
            .Setup(service => service.SetAdminThemeAsync(It.IsAny<string>()))
            .Returns(Task.CompletedTask);
    }

    [Fact]
    public async Task ExecuteAsync_UnknownSiteTheme_LogsWarningAndDoesNotPersist()
    {
        var step = CreateStep();
        var context = CreateContext(
            """
            {
              "name": "Themes",
              "site": "NoSuchTheme"
            }
            """,
            "Blog");

        await step.ExecuteAsync(context);

        Assert.Empty(context.Errors);
        _siteThemeService.Verify(service => service.SetSiteThemeAsync(It.IsAny<string>()), Times.Never);
        _adminThemeService.Verify(service => service.SetAdminThemeAsync(It.IsAny<string>()), Times.Never);

        var warning = Assert.Single(Warnings());
        Assert.Contains("NoSuchTheme", warning, StringComparison.Ordinal);
        Assert.Contains("Blog", warning, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_KnownSiteTheme_SetsItWithoutWarning()
    {
        InstallTheme("TheBlogTheme");

        var step = CreateStep();
        var context = CreateContext(
            """
            {
              "name": "Themes",
              "site": "TheBlogTheme"
            }
            """,
            "Blog");

        await step.ExecuteAsync(context);

        Assert.Empty(context.Errors);
        Assert.Empty(Warnings());
        _siteThemeService.Verify(service => service.SetSiteThemeAsync("TheBlogTheme"), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_UnknownAdminTheme_LogsWarningAndDoesNotPersist()
    {
        var step = CreateStep();
        var context = CreateContext(
            """
            {
              "name": "Themes",
              "admin": "NoSuchTheme"
            }
            """,
            "Blog");

        await step.ExecuteAsync(context);

        Assert.Empty(context.Errors);
        _adminThemeService.Verify(service => service.SetAdminThemeAsync(It.IsAny<string>()), Times.Never);
        _siteThemeService.Verify(service => service.SetSiteThemeAsync(It.IsAny<string>()), Times.Never);

        var warning = Assert.Single(Warnings());
        Assert.Contains("NoSuchTheme", warning, StringComparison.Ordinal);
        Assert.Contains("Blog", warning, StringComparison.Ordinal);
        Assert.Contains("admin theme", warning, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_InstalledTheme_SetsSiteThemeAndSkipsModule()
    {
        var extensionManager = CreateSampleExtensionManager();
        var siteThemeService = new Mock<ISiteThemeService>();
        var adminThemeService = new Mock<IAdminThemeService>();
        var logger = new Mock<ILogger<ThemesStep>>();
        logger.Setup(log => log.IsEnabled(LogLevel.Warning)).Returns(true);
        siteThemeService.Setup(service => service.SetSiteThemeAsync(It.IsAny<string>())).Returns(Task.CompletedTask);
        adminThemeService.Setup(service => service.SetAdminThemeAsync(It.IsAny<string>())).Returns(Task.CompletedTask);

        var step = new ThemesStep(siteThemeService.Object, adminThemeService.Object, extensionManager, logger.Object);
        var context = CreateContext(
            """
            {
              "name": "Themes",
              "site": "BaseThemeSample",
              "admin": "ModuleSample"
            }
            """,
            "Blog");

        await step.ExecuteAsync(context);

        Assert.Empty(context.Errors);
        siteThemeService.Verify(service => service.SetSiteThemeAsync("BaseThemeSample"), Times.Once);
        adminThemeService.Verify(service => service.SetAdminThemeAsync(It.IsAny<string>()), Times.Never);

        var warning = Assert.Single(logger.Invocations
            .Where(call => call.Method.Name == nameof(ILogger.Log) && (LogLevel)call.Arguments[0] == LogLevel.Warning)
            .Select(call => call.Arguments[2].ToString()));
        Assert.Contains("ModuleSample", warning, StringComparison.Ordinal);
        Assert.Contains("Blog", warning, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_UnknownSiteTheme_DoesNotBlockKnownAdminTheme()
    {
        InstallTheme("TheAdmin");

        var step = CreateStep();
        var context = CreateContext(
            """
            {
              "name": "Themes",
              "site": "NoSuchTheme",
              "admin": "TheAdmin"
            }
            """,
            "Blog");

        await step.ExecuteAsync(context);

        Assert.Empty(context.Errors);
        _siteThemeService.Verify(service => service.SetSiteThemeAsync(It.IsAny<string>()), Times.Never);
        _adminThemeService.Verify(service => service.SetAdminThemeAsync("TheAdmin"), Times.Once);

        var warning = Assert.Single(Warnings());
        Assert.Contains("NoSuchTheme", warning, StringComparison.Ordinal);
        Assert.DoesNotContain("TheAdmin", warning, StringComparison.Ordinal);
    }

    private ThemesStep CreateStep()
        => new(_siteThemeService.Object, _adminThemeService.Object, _extensionManager.Object, _logger.Object);

    private void InstallTheme(string themeId)
    {
        var manifest = new Mock<IManifestInfo>();
        manifest.SetupGet(info => info.ModuleInfo).Returns(new ThemeAttribute());

        var extension = new Mock<IExtensionInfo>();
        extension.SetupGet(info => info.Exists).Returns(true);
        extension.SetupGet(info => info.Id).Returns(themeId);
        extension.SetupGet(info => info.Manifest).Returns(manifest.Object);

        _extensionManager
            .Setup(manager => manager.GetExtension(themeId))
            .Returns(extension.Object);
    }

    private static RecipeExecutionContext CreateContext(string step, string recipeName)
    {
        return new RecipeExecutionContext
        {
            Name = "Themes",
            Step = JsonNode.Parse(step).AsObject(),
            RecipeDescriptor = new RecipeDescriptor
            {
                Name = recipeName,
            },
        };
    }

    private static ExtensionManager CreateSampleExtensionManager()
    {
        var services = new ServiceCollection()
            .AddSingleton<IHostEnvironment>(new StubHostingEnvironment())
            .AddSingleton<IApplicationContext>(services => new ModularApplicationContext(
                services.GetRequiredService<IHostEnvironment>(),
                [new ModuleNamesProvider()]))
            .AddSingleton<ITypeFeatureProvider, TypeFeatureProvider>()
            .AddSingleton<IFeaturesProvider>(new FeaturesProvider([new ThemeFeatureBuilderEvents()]))
            .AddSingleton<IExtensionDependencyStrategy, ExtensionDependencyStrategy>()
            .AddSingleton<IExtensionDependencyStrategy, ThemeExtensionDependencyStrategy>()
            .AddSingleton<IExtensionPriorityStrategy, ExtensionPriorityStrategy>();

        return new ExtensionManager(services.BuildServiceProvider(), NullLogger<ExtensionManager>.Instance);
    }

    private sealed class ModuleNamesProvider : IModuleNamesProvider
    {
        public IEnumerable<string> GetModuleNames()
            => ["BaseThemeSample", "ModuleSample"];
    }

    private List<string> Warnings()
    {
        return _logger.Invocations
            .Where(call => call.Method.Name == nameof(ILogger.Log) && (LogLevel)call.Arguments[0] == LogLevel.Warning)
            .Select(call => call.Arguments[2].ToString())
            .ToList();
    }
}
