using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using OrchardCore.Admin;
using OrchardCore.ContentManagement.Display.ContentDisplay;
using OrchardCore.ContentManagement.Display.Models;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Lists.Helpers;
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
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly PagerOptions _pagerOptions;

    public ListPartDisplayDriver(
        IContentDefinitionManager contentDefinitionManager,
        IContainerService containerService,
        IUpdateModelAccessor updateModelAccessor,
        IShapeFactory shapeFactory,
        IHttpContextAccessor httpContextAccessor,
        IOptions<PagerOptions> pagerOptions)
    {
        _contentDefinitionManager = contentDefinitionManager;
        _containerService = containerService;
        _updateModelAccessor = updateModelAccessor;
        _shapeFactory = shapeFactory;
        _httpContextAccessor = httpContextAccessor;
        _pagerOptions = pagerOptions.Value;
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

        // When the content type has several list parts, the 'partName' query string value selects the one to display in the admin,
        // and the one to filter and page. Without it, the admin displays the first page of every list, one after the other.
        var listParts = context.TypePartDefinition.ContentTypeDefinition.GetListParts();
        var hasSeveralLists = listParts.Length > 1;
        var partName = hasSeveralLists ? context.TypePartDefinition.Name : null;
        var selectedPartName = hasSeveralLists ? _httpContextAccessor.HttpContext?.Request.Query["partName"].ToString() : null;
        var hasSelection = hasSeveralLists && listParts.Any(part => part.Name == selectedPartName);
        var isSelected = partName == selectedPartName;
        var isRendered = !hasSelection || isSelected;
        var index = hasSelection ? 0 : Array.FindIndex(listParts, part => part.Name == partName);
        var position = index > 0 ? $"10.{index}." : string.Empty;

        return Combine(
            InitializeDisplayListPartDisplayShape(listPart, context, partName, isSelected),
            InitializeDisplayListPartDetailAdminShape(listPart, context, partName, isSelected, position)
                .RenderWhen(static (isRendered) => Task.FromResult(isRendered), isRendered),
            InitializeDisplayListPartNavigationAdminShape(listPart, context, settings, hasSeveralLists, position)
                .RenderWhen(static (isRendered) => Task.FromResult(isRendered), isRendered),
            InitializeDisplayListPartDetailAdminSearchPanelShape(partName)
                .RenderWhen(static (isSelected) => Task.FromResult(isSelected), isSelected),
            InitializeDisplayListPartHeaderAdminShape(listPart, settings, hasSelection ? isSelected && settings.ShowHeader : IsFirstWithHeader(context.TypePartDefinition)),
            InitializeDisplayListPartSummaryAdminShape(listPart, context, settings, hasSeveralLists)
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
        .RenderWhen(() => Task.FromResult(!context.IsNew && IsFirstWithHeader(context.TypePartDefinition)));
    }

    private ShapeResult InitializeEditListPartNavigationAdmin(ListPart part, BuildPartEditorContext context, ListPartSettings settings)
    {
        return Initialize<ListPartNavigationAdminViewModel>("ListPartNavigationAdmin", async model =>
        {
            model.Container = part.ContentItem;
            model.TypePartDefinition = context.TypePartDefinition;
            model.HasSeveralLists = context.TypePartDefinition.ContentTypeDefinition.GetListParts().Length > 1;
            model.ContainedContentTypeDefinitions = (await GetContainedContentTypesAsync(settings)).ToArray();
            model.EnableOrdering = settings.EnableOrdering;
            model.ContainerContentTypeDefinition = context.TypePartDefinition.ContentTypeDefinition;
        })
        .Location("Content:1.5")
        .RenderWhen(static (context) => Task.FromResult(!context.IsNew), context);
    }

    private ShapeResult InitializeDisplayListPartSummaryAdminShape(ListPart listPart, BuildPartDisplayContext context, ListPartSettings settings, bool hasSeveralLists)
    {
        return Initialize<ListPartSummaryAdminViewModel>("ListPartSummaryAdmin", async model =>
        {
            model.ContentItem = listPart.ContentItem;
            model.ContainedContentTypes = settings.ContainedContentTypes ?? [];
            model.ContainedContentTypeDefinitions = (await GetContainedContentTypesAsync(settings)).ToArray();
            model.TypePartDefinition = context.TypePartDefinition;
            model.HasSeveralLists = hasSeveralLists;
        })
        .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Actions:4")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Actions:4");
    }

    private ShapeResult InitializeDisplayListPartHeaderAdminShape(ListPart listPart, ListPartSettings settings, bool isRendered)
    {
        return Initialize<ListPartHeaderAdminViewModel>("ListPartHeaderAdmin", async model =>
        {
            model.ContainerContentItem = listPart.ContentItem;
            model.ContainedContentTypeDefinitions = (await GetContainedContentTypesAsync(settings)).ToArray();
            model.EnableOrdering = settings.EnableOrdering;
        }).Location(OrchardCoreConstants.DisplayType.DetailAdmin, "Content:1")
        .RenderWhen(static (isRendered) => Task.FromResult(isRendered), isRendered);
    }

    private ShapeResult InitializeDisplayListPartNavigationAdminShape(ListPart listPart, BuildPartDisplayContext context, ListPartSettings settings, bool hasSeveralLists, string position)
    {
        return Initialize<ListPartNavigationAdminViewModel>("ListPartNavigationAdmin", async model =>
        {
            model.ContainedContentTypeDefinitions = (await GetContainedContentTypesAsync(settings)).ToArray();
            model.Container = listPart.ContentItem;
            model.TypePartDefinition = context.TypePartDefinition;
            model.HasSeveralLists = hasSeveralLists;
            model.EnableOrdering = settings.EnableOrdering;
            model.ContainerContentTypeDefinition = context.TypePartDefinition.ContentTypeDefinition;
        }).Location(OrchardCoreConstants.DisplayType.DetailAdmin, $"Content:{position}1.5");
    }

    private ShapeResult InitializeDisplayListPartDetailAdminSearchPanelShape(string partName)
    {
        return Initialize<ListPartViewModel>("ListPartDetailAdminSearchPanel", async model =>
        {
            var listPartFilterViewModel = new ListPartFilterViewModel();
            await _updateModelAccessor.ModelUpdater.TryUpdateModelAsync(listPartFilterViewModel, Prefix);

            model.ListPartFilterViewModel = listPartFilterViewModel;
            model.PartName = partName;
        }).Location(OrchardCoreConstants.DisplayType.DetailAdmin, "Content:5");
    }

    private ShapeResult InitializeDisplayListPartDetailAdminShape(ListPart listPart, BuildPartDisplayContext context, string partName, bool isSelected, string position)
    {
        return Initialize("ListPartDetailAdmin", (Func<ListPartViewModel, ValueTask>)(async model =>
        {
            var settings = context.TypePartDefinition.GetSettings<ListPartSettings>();
            var containedItemOptions = new ContainedItemOptions { ListPartName = context.TypePartDefinition.GetFilterName() };
            var listPartFilterViewModel = new ListPartFilterViewModel();


            if (isSelected)
            {
                await _updateModelAccessor.ModelUpdater.TryUpdateModelAsync(listPartFilterViewModel, Prefix);
            }

            containedItemOptions.DisplayText = listPartFilterViewModel.DisplayText;
            containedItemOptions.Status = listPartFilterViewModel.Status;

            model.ListPart = listPart;
            model.ListPartFilterViewModel = listPartFilterViewModel;
            model.ContainedContentTypeDefinitions = await GetContainedContentTypesAsync(settings);
            model.Context = context;
            model.EnableOrdering = settings.EnableOrdering;
            model.PartName = partName;

            if (settings.ShowFullPager)
            {
                var pager = await GetPagerAsync(context, isSelected);

                model.ContentItems = (await _containerService.QueryContainedItemsAsync(
                    listPart.ContentItem.ContentItemId,
                    settings.EnableOrdering,
                    pager,
                    containedItemOptions)).ToArray();

                var totalItemCount = await _containerService.GetItemCountAsync(listPart.ContentItem.ContentItemId, containedItemOptions);

                model.Pager = await _shapeFactory.PagerAsync(pager, totalItemCount, GetRouteValues(partName));
            }
            else
            {
                var pagerSlim = await GetPagerSlimAsync(context, isSelected);

                model.ContentItems = (await _containerService.QueryContainedItemsAsync(
                    listPart.ContentItem.ContentItemId,
                    settings.EnableOrdering,
                    pagerSlim,
                    containedItemOptions)).ToArray();

                model.Pager = await _shapeFactory.PagerSlimAsync(pagerSlim, GetUrlParams(partName));
            }

            model.IsOrdering = isSelected && model.EnableOrdering && model.ContentItems.Count() > 1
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
        .Location(OrchardCoreConstants.DisplayType.DetailAdmin, $"Content:{position}10");
    }

    private ShapeResult InitializeDisplayListPartDisplayShape(ListPart listPart, BuildPartDisplayContext context, string partName, bool isSelected)
    {
        return Initialize<ListPartViewModel>(GetDisplayShapeType(context), async model =>
        {
            var settings = context.TypePartDefinition.GetSettings<ListPartSettings>();
            var containedItemOptions = new ContainedItemOptions { ListPartName = context.TypePartDefinition.GetFilterName() };

            model.ContainedContentTypeDefinitions = await GetContainedContentTypesAsync(settings);
            model.Context = context;
            model.ListPart = listPart;
            model.PartName = partName;

            if (settings.ShowFullPager)
            {
                var pager = await GetPagerAsync(context, isSelected);

                model.ContentItems = await _containerService.QueryContainedItemsAsync(
                    listPart.ContentItem.ContentItemId,
                    settings.EnableOrdering,
                    pager,
                    containedItemOptions);

                containedItemOptions.Status = ContentsStatus.Published;
                var totalItemCount = await _containerService.GetItemCountAsync(listPart.ContentItem.ContentItemId, containedItemOptions);

                model.Pager = await _shapeFactory.PagerAsync(pager, totalItemCount, GetRouteValues(partName));
            }
            else
            {
                var pagerSlim = await GetPagerSlimAsync(context, isSelected);

                model.ContentItems = await _containerService.QueryContainedItemsAsync(
                    listPart.ContentItem.ContentItemId,
                    settings.EnableOrdering,
                    pagerSlim,
                    containedItemOptions);

                model.Pager = await _shapeFactory.PagerSlimAsync(pagerSlim, GetUrlParams(partName));
            }
        })
        .Location(OrchardCoreConstants.DisplayType.Detail, "Content:10");
    }

    private async Task<PagerSlim> GetPagerSlimAsync(BuildPartDisplayContext context, bool isSelected)
    {
        var settings = context.TypePartDefinition.GetSettings<ListPartSettings>();
        var pagerParameters = new PagerSlimParameters();

        if (isSelected)
        {
            await context.Updater.TryUpdateModelAsync(pagerParameters);
        }

        var pageSize = _pagerOptions.GetPageSize(pagerParameters.PageSize, settings.PageSize);

        return new PagerSlim(pagerParameters.Before, pagerParameters.After, pageSize);
    }

    private async Task<Pager> GetPagerAsync(BuildPartDisplayContext context, bool isSelected)
    {
        var settings = context.TypePartDefinition.GetSettings<ListPartSettings>();
        var pagerParameters = new PagerParameters();

        if (isSelected)
        {
            await context.Updater.TryUpdateModelAsync(pagerParameters);
        }

        var pageSize = _pagerOptions.GetPageSize(pagerParameters.PageSize, settings.PageSize);

        return new Pager(pagerParameters.Page, pageSize, pageSize);
    }

    // The header displays the container, so it's rendered once when several lists are displayed.
    private static bool IsFirstWithHeader(ContentTypePartDefinition listPart)
        => listPart.ContentTypeDefinition.GetListParts().FirstOrDefault(part => part.GetSettings<ListPartSettings>().ShowHeader)?.Name == listPart.Name;

    private static RouteValueDictionary GetRouteValues(string partName)
        => partName == null ? null : new RouteValueDictionary { ["partName"] = partName };

    private static Dictionary<string, string> GetUrlParams(string partName)
        => partName == null ? null : new Dictionary<string, string> { ["partName"] = partName };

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
