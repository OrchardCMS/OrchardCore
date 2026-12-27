using Microsoft.Extensions.Logging;
using OrchardCore.ResourceManagement;

namespace OrchardCore.Resources.Services;

public class ResourcesTagHelperProcessor : IResourcesTagHelperProcessor
{
    private readonly IResourceManager _resourceManager;
    private readonly ILogger<ResourcesTagHelperProcessor> _logger;
    private RenderedSlots _renderedSlots;
    private RenderedSlots _warnedSlots;

    public ResourcesTagHelperProcessor(IResourceManager resourceManager, ILogger<ResourcesTagHelperProcessor> logger)
    {
        _resourceManager = resourceManager;
        _logger = logger;
    }

    public Task ProcessAsync(ResourcesTagHelperProcessorContext context)
    {
        switch (context.Type)
        {
            case ResourceTagType.Meta:
                RenderSlot(RenderedSlots.Meta, ResourceTagType.Meta, context.Writer);
                break;
            case ResourceTagType.HeadLink:
                RenderSlot(RenderedSlots.HeadLink, ResourceTagType.HeadLink, context.Writer);
                break;
            case ResourceTagType.Stylesheet:
                RenderSlot(RenderedSlots.Stylesheet, ResourceTagType.Stylesheet, context.Writer);
                break;
            case ResourceTagType.HeadScript:
                RenderSlot(RenderedSlots.HeadScript, ResourceTagType.HeadScript, context.Writer);
                break;
            case ResourceTagType.FootScript:
                RenderSlot(RenderedSlots.FootScript, ResourceTagType.FootScript, context.Writer);
                break;
            case ResourceTagType.Header:
                RenderSlot(RenderedSlots.Meta, ResourceTagType.Meta, context.Writer);
                RenderSlot(RenderedSlots.HeadLink, ResourceTagType.HeadLink, context.Writer);
                RenderSlot(RenderedSlots.Stylesheet, ResourceTagType.Stylesheet, context.Writer);
                RenderSlot(RenderedSlots.HeadScript, ResourceTagType.HeadScript, context.Writer);
                break;
            case ResourceTagType.Footer:
                RenderSlot(RenderedSlots.FootScript, ResourceTagType.FootScript, context.Writer);
                break;
            default:
                _logger.LogWarning("Unknown {TypeName} value \"{Value}\".", nameof(ResourceTagType), context.Type);
                break;
        }

        return Task.CompletedTask;
    }

    private void RenderSlot(RenderedSlots slot, ResourceTagType tagType, TextWriter writer)
    {
        if ((_renderedSlots & slot) != 0)
        {
            if ((_warnedSlots & slot) == 0)
            {
                _warnedSlots |= slot;
                _logger.LogWarning(
                    "Resource tag type '{ResourceTagType}' has already been rendered in this request and will be skipped. Remove duplicate or overlapping <resources> tags from your layout.",
                    tagType);
            }

            return;
        }

        switch (slot)
        {
            case RenderedSlots.Meta:
                _resourceManager.RenderMeta(writer);
                break;
            case RenderedSlots.HeadLink:
                _resourceManager.RenderHeadLink(writer);
                break;
            case RenderedSlots.Stylesheet:
                _resourceManager.RenderStylesheet(writer);
                break;
            case RenderedSlots.HeadScript:
                _resourceManager.RenderHeadScript(writer);
                break;
            case RenderedSlots.FootScript:
                _resourceManager.RenderFootScript(writer);
                break;
        }

        _renderedSlots |= slot;
    }

    [Flags]
    private enum RenderedSlots
    {
        None = 0,
        Meta = 1 << 0,
        HeadLink = 1 << 1,
        Stylesheet = 1 << 2,
        HeadScript = 1 << 3,
        FootScript = 1 << 4,
    }
}
