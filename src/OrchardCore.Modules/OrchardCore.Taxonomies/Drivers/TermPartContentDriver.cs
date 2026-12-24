using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display.ContentDisplay;
using OrchardCore.ContentManagement.Routing;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Navigation;
using OrchardCore.Taxonomies.Core;
using OrchardCore.Taxonomies.Models;
using OrchardCore.Taxonomies.ViewModels;

namespace OrchardCore.Taxonomies.Drivers;

public sealed class TermPartContentDriver : ContentDisplayDriver
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly AutorouteOptions _autorouteOptions;
    private readonly PagerOptions _pagerOptions;
    private readonly IContentManager _contentManager;

    private IContentsTaxonomyListQueryService _contentsTaxonomyListQueryService;

    public TermPartContentDriver(
        IOptionsMonitor<PagerOptions> pagerOptions,
        IHttpContextAccessor httpContextAccessor,
        IOptions<AutorouteOptions> autorouteOptions,
        IServiceProvider serviceProvider,
        IContentManager contentManager)
    {
        _serviceProvider = serviceProvider;
        _httpContextAccessor = httpContextAccessor;
        _autorouteOptions = autorouteOptions.Value;
        _pagerOptions = pagerOptions.CurrentValue;
        _contentManager = contentManager;
    }

    public override IDisplayResult Display(ContentItem model, BuildDisplayContext context)
    {
        if (!model.TryGet<TermPart>(out var part))
        {
            return null;
        }

        return Initialize<TermPartViewModel>("TermPart", async m =>
        {
            var pager = await GetPagerAsync(context.Updater, _pagerOptions.GetPageSize());

            var (totalItemCount, containedItems) = await QueryTermItemsAsync(part, pager);
            m.TaxonomyContentItemId = part.TaxonomyContentItemId;
            m.ContentItem = part.ContentItem;
            m.ContentItems = containedItems;

            var routeValues = new RouteValueDictionary(_autorouteOptions.GlobalRouteValues);

            routeValues[_autorouteOptions.ContentItemIdKey] = part.ContentItem.ContentItemId;

            if (_httpContextAccessor.HttpContext?.Request?.RouteValues is not null &&
            _httpContextAccessor.HttpContext.Request.RouteValues.TryGetValue(_autorouteOptions.JsonPathKey, out var jsonPath))
            {
                routeValues[_autorouteOptions.JsonPathKey] = jsonPath;
            }

            m.Pager = await context.ShapeFactory.PagerAsync(pager, totalItemCount, routeValues);
        }).Location(OrchardCoreConstants.DisplayType.Detail, "Content:5");
    }

    private async Task<(int, IEnumerable<ContentItem>)> QueryTermItemsAsync(TermPart termPart, Pager pager)
    {
        // Resolved on demand as the driver is built for every displayed content item, while only terms are queried.
        _contentsTaxonomyListQueryService ??= _serviceProvider.GetRequiredService<IContentsTaxonomyListQueryService>();

        var query = await _contentsTaxonomyListQueryService.QueryAsync(termPart, pager);

        var totalItems = await query.CountAsync();

        var containedItems = await query.ListAsync();

        await _contentManager.LoadAsync(containedItems);

        return (totalItems, containedItems);
    }

    private static async Task<Pager> GetPagerAsync(IUpdateModel updater, int pageSize)
    {
        var pagerParameters = new PagerParameters();

        await updater.TryUpdateModelAsync(pagerParameters);

        var pager = new Pager(pagerParameters, pageSize);

        return pager;
    }
}
