using Microsoft.Extensions.Options;
using OrchardCore.Admin;
using OrchardCore.ContentManagement.Display.ContentDisplay;
using OrchardCore.ContentManagement.Display.Models;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Lists.Models;
using OrchardCore.Lists.Services;
using OrchardCore.Lists.ViewModels;
using OrchardCore.Navigation;

namespace OrchardCore.Lists.Drivers;

public sealed class ListPartDisplayDriver : ContentPartDisplayDriver<ListPart>
{
    private readonly IContentDefinitionManager _contentDefinitionManager;
    private readonly IContainerService _containerService;
    private readonly IUpdateModelAccessor _updateModelAccessor;
    private readonly IShapeFactory _shapeFactory;
    private readonly PagerOptions _pagerOptions;

    public ListPartDisplayDriver(
        IContentDefinitionManager contentDefinitionManager,
        IContainerService containerService,
        IUpdateModelAccessor updateModelAccessor,
        IShapeFactory shapeFactory,
        IOptionsMonitor<PagerOptions> pagerOptions)
    {
        _contentDefinitionManager = contentDefinitionManager;
        _containerService = containerService;
        _updateModelAccessor = updateModelAccessor;
        _shapeFactory = shapeFactory;
        _pagerOptions = pagerOptions.CurrentValue;
    }

    public override IDisplayResult Edit(ListPart part, BuildPartEditorContext context)
    {
        var settings = context.TypePartDefinition.GetSettings<ListPartSettings>();

        return Combine(
            InitializeEditListPartNavigationAdmin(part, context, settings),
            InitializeEditListPartHeaderAdmin(part, context, settings)
        );
    }

    public override IDisplayResult Display(ListPart listPart, BuildPartDisplayContext context)
    {
        var settings = context.TypePartDefinition.GetSettings<ListPartSettings>();

        return Combine(
            InitializeDisplayListPartDisplayShape(listPart, context),
            InitializeDisplayListPartDetailAdminShape(listPart, context),
            InitializeDisplayListPartNavigationAdminShape(listPart, context, settings),
            InitializeDisplayListPartDetailAdminSearchPanelShape(),
            InitializeDisplayListPartHeaderAdminShape(listPart, settings),
            InitializeDisplayListPartSummaryAdminShape(listPart)
        );
    }

    private ShapeResult InitializeEditListPartHeaderAdmin(ListPart part, BuildPartEditorContext context, ListPartSettings settings)
    {
        return Initialize<ListPartHeaderAdminViewModel>("ListPartHeaderAdmin", async model =>
        {
            model.ContainerContentItem = part.ContentItem;
            model.ContainedContentTypeDefinitions = (await GetContainedContentTypesAsync(settings)).ToArray();
            model.EnableOrdering = settings.EnableOrdering;
        }).Location("Content:1")
        .RenderWhen(() => Task.FromResult(!context.IsNew && settings.ShowHeader));
    }

    private ShapeResult InitializeEditListPartNavigationAdmin(ListPart part, BuildPartEditorContext context, ListPartSettings settings)
    {
        return Initialize<ListPartNavigationAdminViewModel>("ListPartNavigationAdmin", async model =>
        {
            model.Container = part.ContentItem;
            model.ContainedContentTypeDefinitions = (await GetContainedContentTypesAsync(settings)).ToArray();
            model.EnableOrdering = settings.EnableOrdering;
            model.ContainerContentTypeDefinition = context.TypePartDefinition.ContentTypeDefinition;
        })
        .Location("Content:1.5")
        .RenderWhen(static (context) => Task.FromResult(!context.IsNew), context);
    }

    private ShapeResult InitializeDisplayListPartSummaryAdminShape(ListPart listPart)
    {
        return Initialize<ListPartSummaryAdminViewModel>("ListPartSummaryAdmin", async model =>
        {
            var contentTypeDefinition = await _contentDefinitionManager.GetTypeDefinitionAsync(listPart.ContentItem.ContentType);

            var listPartSettings = contentTypeDefinition.Parts
                .FirstOrDefault(part => part.Name == nameof(ListPart))
                ?.GetSettings<ListPartSettings>();

            model.ContentItem = listPart.ContentItem;
            model.ContainedContentTypes = listPartSettings?.ContainedContentTypes ?? Array.Empty<string>();
            model.ContainedContentTypeDefinitions = listPartSettings is null
                ? []
                : (await GetContainedContentTypesAsync(listPartSettings)).ToArray();
        })
        .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Actions:4")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Actions:4");
    }

    private ShapeResult InitializeDisplayListPartHeaderAdminShape(ListPart listPart, ListPartSettings settings)
    {
        return Initialize<ListPartHeaderAdminViewModel>("ListPartHeaderAdmin", async model =>
        {
            model.ContainerContentItem = listPart.ContentItem;
            model.ContainedContentTypeDefinitions = (await GetContainedContentTypesAsync(settings)).ToArray();
            model.EnableOrdering = settings.EnableOrdering;
        }).Location(OrchardCoreConstants.DisplayType.DetailAdmin, "Content:1")
        .RenderWhen(static (settings) => Task.FromResult(settings.ShowHeader), settings);
    }

    private ShapeResult InitializeDisplayListPartNavigationAdminShape(ListPart listPart, BuildPartDisplayContext context, ListPartSettings settings)
    {
        return Initialize<ListPartNavigationAdminViewModel>("ListPartNavigationAdmin", async model =>
        {
            model.ContainedContentTypeDefinitions = (await GetContainedContentTypesAsync(settings)).ToArray();
            model.Container = listPart.ContentItem;
            model.EnableOrdering = settings.EnableOrdering;
            model.ContainerContentTypeDefinition = context.TypePartDefinition.ContentTypeDefinition;
        }).Location(OrchardCoreConstants.DisplayType.DetailAdmin, "Content:1.5");
    }

    private ShapeResult InitializeDisplayListPartDetailAdminSearchPanelShape()
    {
        return Initialize<ListPartViewModel>("ListPartDetailAdminSearchPanel", async model =>
        {
            var listPartFilterViewModel = new ListPartFilterViewModel();
            await _updateModelAccessor.ModelUpdater.TryUpdateModelAsync(listPartFilterViewModel, Prefix);

            model.ListPartFilterViewModel = listPartFilterViewModel;

        }).Location(OrchardCoreConstants.DisplayType.DetailAdmin, "Content:5");
    }


    private ShapeResult InitializeDisplayListPartDetailAdminShape(ListPart listPart, BuildPartDisplayContext context)
    {
        return Initialize("ListPartDetailAdmin", (Func<ListPartViewModel, ValueTask>)(async model =>
        {
            var settings = context.TypePartDefinition.GetSettings<ListPartSettings>();
            var containedItemOptions = new ContainedItemOptions();
            var listPartFilterViewModel = new ListPartFilterViewModel();

            await _updateModelAccessor.ModelUpdater.TryUpdateModelAsync(listPartFilterViewModel, Prefix);
            containedItemOptions.DisplayText = listPartFilterViewModel.DisplayText;
            containedItemOptions.Status = listPartFilterViewModel.Status;

            model.ListPart = listPart;
            model.ListPartFilterViewModel = listPartFilterViewModel;
            model.ContainedContentTypeDefinitions = await GetContainedContentTypesAsync(settings);
            model.Context = context;
            model.EnableOrdering = settings.EnableOrdering;

            if (settings.ShowFullPager)
            {
                var pager = await GetPagerAsync(context);

                model.ContentItems = (await _containerService.QueryContainedItemsAsync(
                    listPart.ContentItem.ContentItemId,
                    settings.EnableOrdering,
                    pager,
                    containedItemOptions)).ToArray();

                var totalItemCount = await _containerService.GetItemCountAsync(listPart.ContentItem.ContentItemId, containedItemOptions);

                model.Pager = await _shapeFactory.PagerAsync(pager, totalItemCount);
            }
            else
            {
                var pagerSlim = await GetPagerSlimAsync(context);

                model.ContentItems = (await _containerService.QueryContainedItemsAsync(
                    listPart.ContentItem.ContentItemId,
                    settings.EnableOrdering,
                    pagerSlim,
                    containedItemOptions)).ToArray();

                model.Pager = await _shapeFactory.PagerSlimAsync(pagerSlim);
            }

            model.IsOrdering = model.EnableOrdering && model.ContentItems.Count() > 1
                && listPartFilterViewModel.Status == ContentsStatus.Latest
                && string.IsNullOrEmpty(listPartFilterViewModel.DisplayText);

            var enableOrdering = model.IsOrdering;
            model.List = new AdminListContext<ListPartAdminListEntry>
            {
                Source = model.ContentItems.Select(item => new ListPartAdminListEntry
                {
                    ContentItem = item,
                    EnableOrdering = enableOrdering,
                    GroupId = context.GroupId,
                    Updater = context.Updater,
                }).ToArray(),
                Layout = enableOrdering ? AdminListLayout.List : null,
                Pager = model.Pager,
                ShowLayoutSelector = !enableOrdering,
                ShowToolbar = false,
            };
        }))
        .Location(OrchardCoreConstants.DisplayType.DetailAdmin, "Content:10");
    }

    private ShapeResult InitializeDisplayListPartDisplayShape(ListPart listPart, BuildPartDisplayContext context)
    {
        return Initialize<ListPartViewModel>(GetDisplayShapeType(context), async model =>
        {
            var settings = context.TypePartDefinition.GetSettings<ListPartSettings>();
            var containedItemOptions = new ContainedItemOptions();

            model.ContainedContentTypeDefinitions = await GetContainedContentTypesAsync(settings);
            model.Context = context;
            model.ListPart = listPart;

            if (settings.ShowFullPager)
            {
                var pager = await GetPagerAsync(context);

                model.ContentItems = await _containerService.QueryContainedItemsAsync(
                    listPart.ContentItem.ContentItemId,
                    settings.EnableOrdering,
                    pager,
                    containedItemOptions);

                containedItemOptions.Status = ContentsStatus.Published;
                var totalItemCount = await _containerService.GetItemCountAsync(listPart.ContentItem.ContentItemId, containedItemOptions);

                model.Pager = await _shapeFactory.PagerAsync(pager, totalItemCount);
            }
            else
            {
                var pagerSlim = await GetPagerSlimAsync(context);

                model.ContentItems = await _containerService.QueryContainedItemsAsync(
                    listPart.ContentItem.ContentItemId,
                    settings.EnableOrdering,
                    pagerSlim,
                    containedItemOptions);

                model.Pager = await _shapeFactory.PagerSlimAsync(pagerSlim);
            }
        })
        .Location(OrchardCoreConstants.DisplayType.Detail, "Content:10");
    }

    private async Task<PagerSlim> GetPagerSlimAsync(BuildPartDisplayContext context)
    {
        var settings = context.TypePartDefinition.GetSettings<ListPartSettings>();
        var pagerParameters = new PagerSlimParameters();
        await context.Updater.TryUpdateModelAsync(pagerParameters);

        var pageSize = _pagerOptions.GetPageSize(pagerParameters.PageSize, settings.PageSize);

        return new PagerSlim(pagerParameters.Before, pagerParameters.After, pageSize);
    }

    private async Task<Pager> GetPagerAsync(BuildPartDisplayContext context)
    {
        var settings = context.TypePartDefinition.GetSettings<ListPartSettings>();
        var pagerParameters = new PagerParameters();
        await context.Updater.TryUpdateModelAsync(pagerParameters);

        var pageSize = _pagerOptions.GetPageSize(pagerParameters.PageSize, settings.PageSize);

        return new Pager(pagerParameters.Page, pageSize, pageSize);
    }

    private async Task<IEnumerable<ContentTypeDefinition>> GetContainedContentTypesAsync(ListPartSettings settings)
    {
        var contentTypes = settings.ContainedContentTypes ?? [];
        var definitions = new List<ContentTypeDefinition>();

        foreach (var contentType in contentTypes)
        {
            var definition = await _contentDefinitionManager.GetTypeDefinitionAsync(contentType);

            if (definition == null)
            {
                continue;
            }

            definitions.Add(definition);
        }

        return definitions;
    }
}
