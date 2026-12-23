using Microsoft.Extensions.Logging;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Layout;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.Modules;

namespace OrchardCore.DisplayManagement;

public class DisplayManager<TModel> : BaseDisplayManager, IDisplayManager<TModel>
{
    // They allow to customize the shape of each model type.
    private static readonly AlternateCache<(string ShapeType, string ModelName)> s_displayAlternates = new(static key => [$"{key.ShapeType}__{key.ModelName}"]);
    private static readonly AlternateCache<(string ShapeType, string ModelName)> s_editorAlternates = new(static key => [$"{key.ModelName}_Edit", $"{key.ShapeType}__{key.ModelName}"]);

    private readonly IEnumerable<IDisplayDriver<TModel>> _drivers;
    private readonly ILayoutAccessor _layoutAccessor;
    private readonly ILogger _logger;

    public DisplayManager(
        IEnumerable<IDisplayDriver<TModel>> drivers,
        IEnumerable<IShapePlacementProvider> placementProviders,
        ILogger<DisplayManager<TModel>> logger,
        ILayoutAccessor layoutAccessor
        ) : base(placementProviders)
    {
        _layoutAccessor = layoutAccessor;
        _drivers = drivers;
        _logger = logger;
    }

    public async Task<Shape> BuildDisplayAsync(TModel model, IUpdateModel updater, string displayType = null, string group = null)
    {
        var actualShapeType = typeof(TModel).Name;
        var modelTypeName = model.GetType().Name;

        var actualDisplayType = string.IsNullOrEmpty(displayType) ? OrchardCoreConstants.DisplayType.Detail : displayType;

        // _[DisplayType] is only added for the ones different than Detail
        if (actualDisplayType != OrchardCoreConstants.DisplayType.Detail)
        {
            actualShapeType = actualShapeType + "_" + actualDisplayType;
        }

        var shape = CreateContentShape(actualShapeType, model);
        shape.Alternates = s_displayAlternates.Get((actualShapeType, modelTypeName));

        var context = new BuildDisplayContext(
            shape,
            actualDisplayType,
            group ?? "",
            _layoutAccessor.Layout,
            new ModelStateWrapperUpdater(updater)
        );

        await BindPlacementAsync(context);

        await _drivers.InvokeAsync(async (driver, model, context) =>
        {
            var result = await driver.BuildDisplayAsync(model, context);
            if (result != null)
            {
                await result.ApplyAsync(context);
            }
        }, model, context, _logger);

        return shape;
    }

    public async Task<Shape> BuildEditorAsync(TModel model, IUpdateModel updater, bool isNew, string group, string htmlPrefix)
    {
        var actualShapeType = typeof(TModel).Name + "_Edit";
        var modelTypeName = model.GetType().Name;

        var shape = CreateContentShape(actualShapeType, model);
        shape.Alternates = s_editorAlternates.Get((actualShapeType, modelTypeName));

        var context = new BuildEditorContext(
            shape,
            group ?? "",
            isNew,
            htmlPrefix,
            _layoutAccessor.Layout,
            new ModelStateWrapperUpdater(updater)
        );

        await BindPlacementAsync(context);

        await _drivers.InvokeAsync(async (driver, model, context) =>
        {
            var result = await driver.BuildEditorAsync(model, context);
            if (result != null)
            {
                await result.ApplyAsync(context);
            }
        }, model, context, _logger);

        return shape;
    }

    public async Task<Shape> UpdateEditorAsync(TModel model, IUpdateModel updater, bool isNew, string group, string htmlPrefix)
    {
        var actualShapeType = typeof(TModel).Name + "_Edit";
        var modelTypeName = model.GetType().Name;

        var shape = CreateContentShape(actualShapeType, model);
        shape.Alternates = s_editorAlternates.Get((actualShapeType, modelTypeName));

        var context = new UpdateEditorContext(
            shape,
            group ?? "",
            isNew,
            htmlPrefix,
            _layoutAccessor.Layout,
            new ModelStateWrapperUpdater(updater)
        );

        await BindPlacementAsync(context);

        await _drivers.InvokeAsync(async (driver, model, context) =>
        {
            var result = await driver.UpdateEditorAsync(model, context);
            if (result != null)
            {
                await result.ApplyAsync(context);
            }
        }, model, context, _logger);

        return shape;
    }
}
