using Microsoft.Extensions.Logging;
using OrchardCore.ContentManagement.Display.ContentDisplay;
using OrchardCore.ContentManagement.Display.ViewModels;
using OrchardCore.ContentManagement.Handlers;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Layout;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.Modules;

namespace OrchardCore.ContentManagement.Display;

/// <summary>
/// The default implementation of <see cref="IContentItemDisplayManager"/>. It is used to render
/// <see cref="ContentItem"/> objects by leveraging any <see cref="IContentDisplayHandler"/>
/// implementation. The resulting shapes are targeting the stereotype of the content item
/// to display.
/// </summary>
public class ContentItemDisplayManager : BaseDisplayManager, IContentItemDisplayManager
{
    private readonly IEnumerable<IContentDisplayHandler> _handlers;
    private readonly IContentDefinitionManager _contentDefinitionManager;
    private readonly ILayoutAccessor _layoutAccessor;
    private readonly ILogger _logger;

    public ContentItemDisplayManager(
        IEnumerable<IContentDisplayHandler> handlers,
        IContentDefinitionManager contentDefinitionManager,
        IEnumerable<IShapePlacementProvider> placementProviders,
        ILogger<ContentItemDisplayManager> logger,
        ILayoutAccessor layoutAccessor
        ) : base(placementProviders)
    {
        _handlers = handlers;
        _contentDefinitionManager = contentDefinitionManager;
        _layoutAccessor = layoutAccessor;
        _logger = logger;
    }

    public async Task<Shape> BuildDisplayAsync(ContentItem contentItem, IUpdateModel updater, string displayType, string groupId)
    {
        ArgumentNullException.ThrowIfNull(contentItem);

        var contentTypeDefinition = await _contentDefinitionManager.GetTypeDefinitionAsync(contentItem.ContentType)
            ?? throw new NullReferenceException($"Content Type {contentItem.ContentType} does not exist.");

        var actualDisplayType = string.IsNullOrEmpty(displayType) ? OrchardCoreConstants.DisplayType.Detail : displayType;
        var actualShapeType = contentTypeDefinition.TryGetStereotype(out var stereotype) ? stereotype : "Content";

        // [DisplayType] is only added for the ones different than Detail
        if (actualDisplayType != OrchardCoreConstants.DisplayType.Detail)
        {
            actualShapeType = actualShapeType + "_" + actualDisplayType;
        }

        var itemShape = CreateContentShape(actualShapeType, new ContentItemViewModel(contentItem) { Stereotype = stereotype });
        itemShape.DisplayType = actualDisplayType;
        itemShape.Alternates = ContentItemAlternatesFactory.GetDisplayAlternates(
            stereotype,
            actualDisplayType,
            actualShapeType,
            contentItem.ContentType);

        var context = new BuildDisplayContext(
            itemShape,
            actualDisplayType,
            groupId,
            _layoutAccessor.Layout,
            new ModelStateWrapperUpdater(updater)
        );

        await BindPlacementAsync(context);

        await _handlers.InvokeAsync((handler, contentItem, context) => handler.BuildDisplayAsync(contentItem, context), contentItem, context, _logger);

        return context.Shape;
    }

    public async Task<Shape> BuildEditorAsync(ContentItem contentItem, IUpdateModel updater, bool isNew, string groupId, string htmlFieldPrefix)
    {
        ArgumentNullException.ThrowIfNull(contentItem);

        var contentTypeDefinition = await _contentDefinitionManager.GetTypeDefinitionAsync(contentItem.ContentType)
            ?? throw new NullReferenceException($"Content Type {contentItem.ContentType} does not exist.");

        var itemShape = CreateEditorShape(contentItem, contentTypeDefinition);

        var context = new BuildEditorContext(
            itemShape,
            groupId,
            isNew,
            htmlFieldPrefix,
            _layoutAccessor.Layout,
            new ModelStateWrapperUpdater(updater)
        );

        await BindPlacementAsync(context);

        await _handlers.InvokeAsync((handler, contentItem, context) => handler.BuildEditorAsync(contentItem, context), contentItem, context, _logger);

        return context.Shape;
    }

    public async Task<Shape> UpdateEditorAsync(ContentItem contentItem, IUpdateModel updater, bool isNew, string groupId, string htmlFieldPrefix)
    {
        ArgumentNullException.ThrowIfNull(contentItem);

        var contentTypeDefinition = await _contentDefinitionManager.LoadTypeDefinitionAsync(contentItem.ContentType)
            ?? throw new NullReferenceException($"Content Type {contentItem.ContentType} does not exist.");

        var itemShape = CreateEditorShape(contentItem, contentTypeDefinition);

        var context = new UpdateEditorContext(
            itemShape,
            groupId,
            isNew,
            htmlFieldPrefix,
            _layoutAccessor.Layout,
            new ModelStateWrapperUpdater(updater)
        );

        await BindPlacementAsync(context);

        var updateContentContext = new UpdateContentContext(contentItem);

        await _handlers.InvokeAsync((handler, contentItem, context) => handler.UpdateEditorAsync(contentItem, context), contentItem, context, _logger);

        return context.Shape;
    }

    private static Shape CreateEditorShape(ContentItem contentItem, ContentTypeDefinition contentTypeDefinition)
    {
        var shapeType = contentTypeDefinition.TryGetStereotype(out var stereotype) ? stereotype + "_Edit" : "Content_Edit";

        var shape = CreateContentShape(shapeType, new ContentItemViewModel(contentItem) { Stereotype = stereotype });
        shape.Alternates = ContentItemAlternatesFactory.GetEditorAlternates(stereotype, shapeType, contentItem.ContentType);

        return shape;
    }
}
