using Microsoft.Extensions.Logging;
using OrchardCore.ResourceManagement;
using OrchardCore.Resources.Services;

namespace OrchardCore.Tests.Modules.OrchardCore.Resources;

public sealed class ResourcesTagHelperProcessorTests
{
    [Fact]
    public async Task ProcessAsync_IndividualHeadTags_RendersEachSlotOnce()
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
    public async Task ProcessAsync_HeaderAfterIndividualTag_SkipsAlreadyRenderedSlotAndLogsWarningOnce(ResourceTagType individualType)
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
        resourceManager.Verify(x => x.RenderMeta(It.IsAny<TextWriter>()), Times.Once);
        resourceManager.Verify(x => x.RenderHeadLink(It.IsAny<TextWriter>()), Times.Once);
        resourceManager.Verify(x => x.RenderStylesheet(It.IsAny<TextWriter>()), Times.Once);
        resourceManager.Verify(x => x.RenderHeadScript(It.IsAny<TextWriter>()), Times.Once);
        Assert.Equal(4, logger.Warnings.Count);
    }

    [Theory]
    [InlineData(ResourceTagType.Meta)]
    [InlineData(ResourceTagType.HeadLink)]
    [InlineData(ResourceTagType.Stylesheet)]
    [InlineData(ResourceTagType.HeadScript)]
    public async Task ProcessAsync_IndividualTagAfterHeader_SkipsSlotAndLogsWarningOnce(ResourceTagType individualType)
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
        resourceManager.Verify(x => x.RenderMeta(It.IsAny<TextWriter>()), Times.Once);
        resourceManager.Verify(x => x.RenderHeadLink(It.IsAny<TextWriter>()), Times.Once);
        resourceManager.Verify(x => x.RenderStylesheet(It.IsAny<TextWriter>()), Times.Once);
        resourceManager.Verify(x => x.RenderHeadScript(It.IsAny<TextWriter>()), Times.Once);
        var warning = Assert.Single(logger.Warnings);
        Assert.Contains(individualType.ToString(), warning, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ProcessAsync_HeaderCalledMultipleTimes_RendersEachSlotOnceAndWarnsOncePerSlot()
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
        resourceManager.Verify(x => x.RenderMeta(It.IsAny<TextWriter>()), Times.Once);
        resourceManager.Verify(x => x.RenderHeadLink(It.IsAny<TextWriter>()), Times.Once);
        resourceManager.Verify(x => x.RenderStylesheet(It.IsAny<TextWriter>()), Times.Once);
        resourceManager.Verify(x => x.RenderHeadScript(It.IsAny<TextWriter>()), Times.Once);
        Assert.Equal(4, logger.Warnings.Count);
    }

    [Theory]
    [InlineData(ResourceTagType.FootScript, ResourceTagType.Footer)]
    [InlineData(ResourceTagType.Footer, ResourceTagType.FootScript)]
    [InlineData(ResourceTagType.Footer, ResourceTagType.Footer)]
    [InlineData(ResourceTagType.FootScript, ResourceTagType.FootScript)]
    public async Task ProcessAsync_FootScriptAndFooterBothCalled_RendersFootScriptOnceAndWarnsOnce(ResourceTagType first, ResourceTagType second)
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
        resourceManager.Verify(x => x.RenderFootScript(It.IsAny<TextWriter>()), Times.Once);
        var warning = Assert.Single(logger.Warnings);
        Assert.Contains(nameof(ResourceTagType.FootScript), warning, StringComparison.Ordinal);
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

    private static async Task ProcessAsync(ResourcesTagHelperProcessor processor, ResourceTagType type)
    {
        using var writer = new StringWriter();
        await processor.ProcessAsync(new ResourcesTagHelperProcessorContext(type, writer));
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
