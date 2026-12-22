using System.Text.Json.Nodes;
using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Shell;
using OrchardCore.Features.Recipes.Executors;
using OrchardCore.Recipes.Models;

namespace OrchardCore.Tests.Modules.OrchardCore.Features;

public class FeatureStepTests
{
    private readonly Mock<IShellFeaturesManager> _shellFeaturesManager = new();
    private readonly Mock<IExtensionManager> _extensionManager = new();
    private readonly Mock<ILogger<FeatureStep>> _logger = new();

    public FeatureStepTests()
    {
        _logger.Setup(logger => logger.IsEnabled(LogLevel.Warning)).Returns(true);
        _shellFeaturesManager
            .Setup(manager => manager.GetAvailableFeaturesAsync())
            .ReturnsAsync([Feature("OrchardCore.Contents")]);
        _extensionManager
            .Setup(manager => manager.GetFeatures())
            .Returns([Feature("OrchardCore.Contents")]);
    }

    [Fact]
    public async Task ExecuteAsync_UnknownFeature_LogsWarningAndEnablesNothing()
    {
        var step = CreateStep();
        var context = CreateContext(
            """
            {
              "name": "Feature",
              "enable": [ "No.Such.Feature" ]
            }
            """,
            "Blog");

        await step.ExecuteAsync(context);

        Assert.Empty(context.Errors);
        _shellFeaturesManager.Verify(
            manager => manager.UpdateFeaturesAsync(
                It.IsAny<IEnumerable<IFeatureInfo>>(),
                It.IsAny<IEnumerable<IFeatureInfo>>(),
                It.IsAny<bool>()),
            Times.Never);

        var warning = Assert.Single(Warnings());
        Assert.Contains("No.Such.Feature", warning, StringComparison.Ordinal);
        Assert.Contains("Blog", warning, StringComparison.Ordinal);
        Assert.Contains("was not enabled", warning, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_KnownFeature_EnablesItWithoutWarning()
    {
        var step = CreateStep();
        var context = CreateContext(
            """
            {
              "name": "Feature",
              "enable": [ "OrchardCore.Contents" ]
            }
            """,
            "Blog");

        await step.ExecuteAsync(context);

        Assert.Empty(context.Errors);
        Assert.Empty(Warnings());
        _shellFeaturesManager.Verify(
            manager => manager.UpdateFeaturesAsync(
                It.Is<IEnumerable<IFeatureInfo>>(features => !features.Any()),
                It.Is<IEnumerable<IFeatureInfo>>(features => features.Select(feature => feature.Id).ToArray().SequenceEqual(new[] { "OrchardCore.Contents" })),
                true),
            Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_UnknownFeatureToDisable_LogsWarningAndDisablesNothing()
    {
        var step = CreateStep();
        var context = CreateContext(
            """
            {
              "name": "Feature",
              "disable": [ "No.Such.Feature" ]
            }
            """,
            "Blog");

        await step.ExecuteAsync(context);

        Assert.Empty(context.Errors);
        _shellFeaturesManager.Verify(
            manager => manager.UpdateFeaturesAsync(
                It.IsAny<IEnumerable<IFeatureInfo>>(),
                It.IsAny<IEnumerable<IFeatureInfo>>(),
                It.IsAny<bool>()),
            Times.Never);

        var warning = Assert.Single(Warnings());
        Assert.Contains("No.Such.Feature", warning, StringComparison.Ordinal);
        Assert.Contains("Blog", warning, StringComparison.Ordinal);
        Assert.Contains("was not disabled", warning, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_KnownAndUnknownFeatures_EnablesOnlyTheKnownFeature()
    {
        var step = CreateStep();
        var context = CreateContext(
            """
            {
              "name": "Feature",
              "enable": [ "OrchardCore.Contents", "No.Such.Feature" ]
            }
            """,
            "Blog");

        await step.ExecuteAsync(context);

        Assert.Empty(context.Errors);
        _shellFeaturesManager.Verify(
            manager => manager.UpdateFeaturesAsync(
                It.Is<IEnumerable<IFeatureInfo>>(features => !features.Any()),
                It.Is<IEnumerable<IFeatureInfo>>(features => features.Select(feature => feature.Id).ToArray().SequenceEqual(new[] { "OrchardCore.Contents" })),
                true),
            Times.Once);

        var warning = Assert.Single(Warnings());
        Assert.Contains("No.Such.Feature", warning, StringComparison.Ordinal);
        Assert.DoesNotContain("OrchardCore.Contents", warning, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_InstalledFeatureUnavailableOnTenant_SkipsWithoutWarning()
    {
        _extensionManager
            .Setup(manager => manager.GetFeatures())
            .Returns([Feature("OrchardCore.Tenants")]);
        _shellFeaturesManager
            .Setup(manager => manager.GetAvailableFeaturesAsync())
            .ReturnsAsync(Array.Empty<IFeatureInfo>());

        var step = CreateStep();
        var context = CreateContext(
            """
            {
              "name": "Feature",
              "enable": [ "OrchardCore.Tenants" ]
            }
            """,
            "SaaS");

        await step.ExecuteAsync(context);

        Assert.Empty(context.Errors);
        Assert.Empty(Warnings());
        _shellFeaturesManager.Verify(
            manager => manager.UpdateFeaturesAsync(
                It.IsAny<IEnumerable<IFeatureInfo>>(),
                It.IsAny<IEnumerable<IFeatureInfo>>(),
                It.IsAny<bool>()),
            Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_DescriptorNameMissing_LogsFileName()
    {
        var file = new Mock<IFileInfo>();
        file.SetupGet(info => info.Name).Returns("imported.recipe.json");

        var step = CreateStep();
        var context = CreateContext(
            """
            {
              "name": "Feature",
              "enable": [ "No.Such.Feature" ]
            }
            """,
            recipeName: null);
        context.RecipeDescriptor.RecipeFileInfo = file.Object;

        await step.ExecuteAsync(context);

        var warning = Assert.Single(Warnings());
        Assert.Contains("No.Such.Feature", warning, StringComparison.Ordinal);
        Assert.Contains("imported.recipe.json", warning, StringComparison.Ordinal);
    }

    private FeatureStep CreateStep()
        => new(_shellFeaturesManager.Object, _extensionManager.Object, _logger.Object);

    private static RecipeExecutionContext CreateContext(string step, string recipeName)
    {
        return new RecipeExecutionContext
        {
            Name = "Feature",
            Step = JsonNode.Parse(step).AsObject(),
            RecipeDescriptor = new RecipeDescriptor
            {
                Name = recipeName,
            },
        };
    }

    private List<string> Warnings()
    {
        return _logger.Invocations
            .Where(call => call.Method.Name == nameof(ILogger.Log) && (LogLevel)call.Arguments[0] == LogLevel.Warning)
            .Select(call => call.Arguments[2].ToString())
            .ToList();
    }

    private static IFeatureInfo Feature(string id)
    {
        var feature = new Mock<IFeatureInfo>();
        feature.SetupGet(info => info.Id).Returns(id);

        return feature.Object;
    }
}
