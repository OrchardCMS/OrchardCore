using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging;
using OrchardCore.ResourceManagement;
using OrchardCore.Resources.Services;
using OrchardCore.Tests.Stubs;

namespace OrchardCore.Tests.Modules.OrchardCore.Resources;

public sealed class ResourcesTagHelperProcessorTests
{
    [Fact]
    public async Task ProcessAsync_IndividualHeadTags_RendersEachSlotOnceWithoutWarning()
    {
        // Arrange
        var resourceManager = new Mock<IResourceManager>();
        var logger = new CapturingLogger<ResourcesTagHelperProcessor>();
        var processor = new ResourcesTagHelperProcessor(resourceManager.Object, logger);

        // Act
        await ProcessAsync(processor, ResourceTagType.Meta);
        await ProcessAsync(processor, ResourceTagType.HeadLink);
        await ProcessAsync(processor, ResourceTagType.Stylesheet);
        await ProcessAsync(processor, ResourceTagType.HeadScript);

        // Assert
        resourceManager.Verify(x => x.RenderMeta(It.IsAny<TextWriter>()), Times.Once);
        resourceManager.Verify(x => x.RenderHeadLink(It.IsAny<TextWriter>()), Times.Once);
        resourceManager.Verify(x => x.RenderStylesheet(It.IsAny<TextWriter>()), Times.Once);
        resourceManager.Verify(x => x.RenderHeadScript(It.IsAny<TextWriter>()), Times.Once);
        Assert.Empty(logger.Warnings);
    }

    [Theory]
    [InlineData(ResourceTagType.Meta)]
    [InlineData(ResourceTagType.HeadLink)]
    [InlineData(ResourceTagType.Stylesheet)]
    [InlineData(ResourceTagType.HeadScript)]
    public async Task ProcessAsync_HeaderAfterIndividualTag_RendersAllSlotsAndLogsWarningOncePerSlot(ResourceTagType individualType)
    {
        // Arrange
        var resourceManager = new Mock<IResourceManager>();
        var logger = new CapturingLogger<ResourcesTagHelperProcessor>();
        var processor = new ResourcesTagHelperProcessor(resourceManager.Object, logger);

        // Act
        await ProcessAsync(processor, individualType);
        await ProcessAsync(processor, ResourceTagType.Header);
        await ProcessAsync(processor, ResourceTagType.Header);

        // Assert
        resourceManager.Verify(x => x.RenderMeta(It.IsAny<TextWriter>()), Times.Exactly(individualType == ResourceTagType.Meta ? 3 : 2));
        resourceManager.Verify(x => x.RenderHeadLink(It.IsAny<TextWriter>()), Times.Exactly(individualType == ResourceTagType.HeadLink ? 3 : 2));
        resourceManager.Verify(x => x.RenderStylesheet(It.IsAny<TextWriter>()), Times.Exactly(individualType == ResourceTagType.Stylesheet ? 3 : 2));
        resourceManager.Verify(x => x.RenderHeadScript(It.IsAny<TextWriter>()), Times.Exactly(individualType == ResourceTagType.HeadScript ? 3 : 2));
        Assert.Equal(4, logger.Warnings.Count);
    }

    [Theory]
    [InlineData(ResourceTagType.Meta)]
    [InlineData(ResourceTagType.HeadLink)]
    [InlineData(ResourceTagType.Stylesheet)]
    [InlineData(ResourceTagType.HeadScript)]
    public async Task ProcessAsync_IndividualTagAfterHeader_RendersSlotAndLogsWarningOnce(ResourceTagType individualType)
    {
        // Arrange
        var resourceManager = new Mock<IResourceManager>();
        var logger = new CapturingLogger<ResourcesTagHelperProcessor>();
        var processor = new ResourcesTagHelperProcessor(resourceManager.Object, logger);

        // Act
        await ProcessAsync(processor, ResourceTagType.Header);
        await ProcessAsync(processor, individualType);
        await ProcessAsync(processor, individualType);

        // Assert
        resourceManager.Verify(x => x.RenderMeta(It.IsAny<TextWriter>()), Times.Exactly(individualType == ResourceTagType.Meta ? 3 : 1));
        resourceManager.Verify(x => x.RenderHeadLink(It.IsAny<TextWriter>()), Times.Exactly(individualType == ResourceTagType.HeadLink ? 3 : 1));
        resourceManager.Verify(x => x.RenderStylesheet(It.IsAny<TextWriter>()), Times.Exactly(individualType == ResourceTagType.Stylesheet ? 3 : 1));
        resourceManager.Verify(x => x.RenderHeadScript(It.IsAny<TextWriter>()), Times.Exactly(individualType == ResourceTagType.HeadScript ? 3 : 1));
        var warning = Assert.Single(logger.Warnings);
        Assert.Contains(individualType.ToString(), warning, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ProcessAsync_HeaderCalledMultipleTimes_RendersEveryTimeAndWarnsOncePerSlot()
    {
        // Arrange
        var resourceManager = new Mock<IResourceManager>();
        var logger = new CapturingLogger<ResourcesTagHelperProcessor>();
        var processor = new ResourcesTagHelperProcessor(resourceManager.Object, logger);

        // Act
        await ProcessAsync(processor, ResourceTagType.Header);
        await ProcessAsync(processor, ResourceTagType.Header);
        await ProcessAsync(processor, ResourceTagType.Header);

        // Assert
        resourceManager.Verify(x => x.RenderMeta(It.IsAny<TextWriter>()), Times.Exactly(3));
        resourceManager.Verify(x => x.RenderHeadLink(It.IsAny<TextWriter>()), Times.Exactly(3));
        resourceManager.Verify(x => x.RenderStylesheet(It.IsAny<TextWriter>()), Times.Exactly(3));
        resourceManager.Verify(x => x.RenderHeadScript(It.IsAny<TextWriter>()), Times.Exactly(3));
        Assert.Equal(4, logger.Warnings.Count);
    }

    [Theory]
    [InlineData(ResourceTagType.FootScript, ResourceTagType.Footer)]
    [InlineData(ResourceTagType.Footer, ResourceTagType.FootScript)]
    [InlineData(ResourceTagType.Footer, ResourceTagType.Footer)]
    [InlineData(ResourceTagType.FootScript, ResourceTagType.FootScript)]
    public async Task ProcessAsync_FootScriptAndFooterBothCalled_RendersEveryTimeAndWarnsOnce(ResourceTagType first, ResourceTagType second)
    {
        // Arrange
        var resourceManager = new Mock<IResourceManager>();
        var logger = new CapturingLogger<ResourcesTagHelperProcessor>();
        var processor = new ResourcesTagHelperProcessor(resourceManager.Object, logger);

        // Act
        await ProcessAsync(processor, first);
        await ProcessAsync(processor, second);
        await ProcessAsync(processor, second);

        // Assert
        resourceManager.Verify(x => x.RenderFootScript(It.IsAny<TextWriter>()), Times.Exactly(3));
        var warning = Assert.Single(logger.Warnings);
        Assert.Contains(nameof(ResourceTagType.FootScript), warning, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ProcessAsync_ResourceRegisteredBetweenOverlappingCalls_EmitsLateRegisteredResourcesAndWarns()
    {
        // Arrange
        var fileVersionProvider = new Mock<IFileVersionProvider>();
        fileVersionProvider
            .Setup(x => x.AddFileVersionToPath(It.IsAny<PathString>(), It.IsAny<string>()))
            .Returns((PathString _, string path) => path);

        var resourceManager = new ResourceManager(new StaticOptionsMonitor<ResourceManagementOptions>(new ResourceManagementOptions()), fileVersionProvider.Object);
        var logger = new CapturingLogger<ResourcesTagHelperProcessor>();
        var processor = new ResourcesTagHelperProcessor(resourceManager, logger);

        resourceManager.RegisterUrl("stylesheet", "/early.css", null);
        resourceManager.RegisterUrl("script", "/early.js", null).AtFoot();

        // Act
        await ProcessAsync(processor, ResourceTagType.Header);
        resourceManager.RegisterUrl("stylesheet", "/theme.css", null);
        var stylesheetOutput = await ProcessAsync(processor, ResourceTagType.Stylesheet);

        await ProcessAsync(processor, ResourceTagType.Footer);
        resourceManager.RegisterUrl("script", "/theme.js", null).AtFoot();
        resourceManager.RegisterFootScript(new HtmlString("<script>initWidget()</script>"));
        var footScriptOutput = await ProcessAsync(processor, ResourceTagType.FootScript);

        // Assert
        Assert.Contains("/theme.css", stylesheetOutput, StringComparison.Ordinal);
        Assert.Contains("/theme.js", footScriptOutput, StringComparison.Ordinal);
        Assert.Contains("initWidget()", footScriptOutput, StringComparison.Ordinal);
        Assert.Equal(2, logger.Warnings.Count);
        Assert.Contains(logger.Warnings, w => w.Contains(nameof(ResourceTagType.Stylesheet), StringComparison.Ordinal));
        Assert.Contains(logger.Warnings, w => w.Contains(nameof(ResourceTagType.FootScript), StringComparison.Ordinal));
    }

    [Fact]
    public async Task ProcessAsync_HeaderThrowsInLaterSlot_DoesNotMarkAnyHeaderSlotAsRendered()
    {
        // Arrange
        var resourceManager = new Mock<IResourceManager>();
        resourceManager
            .SetupSequence(x => x.RenderHeadScript(It.IsAny<TextWriter>()))
            .Throws(new InvalidOperationException("Missing resource"))
            .Pass();

        var logger = new CapturingLogger<ResourcesTagHelperProcessor>();
        var processor = new ResourcesTagHelperProcessor(resourceManager.Object, logger);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => ProcessAsync(processor, ResourceTagType.Header));
        await ProcessAsync(processor, ResourceTagType.Header);

        resourceManager.Verify(x => x.RenderMeta(It.IsAny<TextWriter>()), Times.Exactly(2));
        resourceManager.Verify(x => x.RenderHeadLink(It.IsAny<TextWriter>()), Times.Exactly(2));
        resourceManager.Verify(x => x.RenderStylesheet(It.IsAny<TextWriter>()), Times.Exactly(2));
        resourceManager.Verify(x => x.RenderHeadScript(It.IsAny<TextWriter>()), Times.Exactly(2));
        Assert.Empty(logger.Warnings);
    }

    [Fact]
    public async Task ProcessAsync_SeparateProcessorInstances_RendersIndependently()
    {
        // Arrange
        var resourceManager = new Mock<IResourceManager>();
        var logger1 = new CapturingLogger<ResourcesTagHelperProcessor>();
        var logger2 = new CapturingLogger<ResourcesTagHelperProcessor>();
        var processor1 = new ResourcesTagHelperProcessor(resourceManager.Object, logger1);
        var processor2 = new ResourcesTagHelperProcessor(resourceManager.Object, logger2);

        // Act
        await ProcessAsync(processor1, ResourceTagType.Header);
        await ProcessAsync(processor1, ResourceTagType.Footer);
        await ProcessAsync(processor2, ResourceTagType.Header);
        await ProcessAsync(processor2, ResourceTagType.Footer);

        // Assert
        resourceManager.Verify(x => x.RenderMeta(It.IsAny<TextWriter>()), Times.Exactly(2));
        resourceManager.Verify(x => x.RenderHeadLink(It.IsAny<TextWriter>()), Times.Exactly(2));
        resourceManager.Verify(x => x.RenderStylesheet(It.IsAny<TextWriter>()), Times.Exactly(2));
        resourceManager.Verify(x => x.RenderHeadScript(It.IsAny<TextWriter>()), Times.Exactly(2));
        resourceManager.Verify(x => x.RenderFootScript(It.IsAny<TextWriter>()), Times.Exactly(2));
        Assert.Empty(logger1.Warnings);
        Assert.Empty(logger2.Warnings);
    }

    [Fact]
    public async Task ProcessAsync_RenderThrows_DoesNotMarkSlotAsRendered()
    {
        // Arrange
        var resourceManager = new Mock<IResourceManager>();
        resourceManager
            .SetupSequence(x => x.RenderStylesheet(It.IsAny<TextWriter>()))
            .Throws(new InvalidOperationException("Missing resource"))
            .Pass();

        var logger = new CapturingLogger<ResourcesTagHelperProcessor>();
        var processor = new ResourcesTagHelperProcessor(resourceManager.Object, logger);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => ProcessAsync(processor, ResourceTagType.Stylesheet));
        await ProcessAsync(processor, ResourceTagType.Stylesheet);

        resourceManager.Verify(x => x.RenderStylesheet(It.IsAny<TextWriter>()), Times.Exactly(2));
        Assert.Empty(logger.Warnings);
    }

    [Fact]
    public async Task ProcessAsync_UnknownResourceTagType_LogsWarning()
    {
        // Arrange
        var resourceManager = new Mock<IResourceManager>();
        var logger = new CapturingLogger<ResourcesTagHelperProcessor>();
        var processor = new ResourcesTagHelperProcessor(resourceManager.Object, logger);

        // Act
        await ProcessAsync(processor, (ResourceTagType)999);

        // Assert
        Assert.Single(logger.Warnings);
    }

    private static async Task<string> ProcessAsync(ResourcesTagHelperProcessor processor, ResourceTagType type)
    {
        using var writer = new StringWriter();
        await processor.ProcessAsync(new ResourcesTagHelperProcessorContext(type, writer));
        return writer.ToString();
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<string> Warnings { get; } = [];

        public IDisposable BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception exception,
            Func<TState, Exception, string> formatter)
        {
            if (logLevel == LogLevel.Warning)
            {
                Warnings.Add(formatter(state, exception));
            }
        }
    }
}
