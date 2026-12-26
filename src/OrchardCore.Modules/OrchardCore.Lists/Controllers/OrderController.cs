using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrchardCore.Admin;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.Contents;
using OrchardCore.Lists.Helpers;
using OrchardCore.Lists.Models;
using OrchardCore.Lists.Services;
using OrchardCore.Navigation;

namespace OrchardCore.Lists.Controllers;

[Admin]
public sealed class OrderController : Controller
{
    private readonly IContainerService _containerService;
    private readonly IContentManager _contentManager;
    private readonly IContentDefinitionManager _contentDefinitionManager;
    private readonly IAuthorizationService _authorizationService;

    public OrderController(
        IContainerService containerService,
        IContentManager contentManager,
        IContentDefinitionManager contentDefinitionManager,
        IAuthorizationService authorizationService)
    {
        _containerService = containerService;
        _contentManager = contentManager;
        _contentDefinitionManager = contentDefinitionManager;
        _authorizationService = authorizationService;
    }

    [HttpPost]
    [Admin("Lists/Order/{containerId?}", "ListOrder")]
    public async Task<IActionResult> UpdateContentItemOrders(string containerId, int oldIndex, int newIndex, PagerSlimParameters pagerSlimParameters, int pageSize, string partName = null)
    {
        var pager = new PagerSlim(pagerSlimParameters, pageSize);
        // Reverse pager as it represents the next page(s), rather than current page
        if (pager.Before != null && pager.After != null)
        {
            var beforeValue = int.Parse(pager.Before);
            beforeValue -= 1;
            var afterValue = int.Parse(pager.After);
            afterValue += 1;
            pager.Before = afterValue.ToString();
            pager.After = beforeValue.ToString();
        }
        else if (pager.Before != null)
        {
            var beforeValue = int.Parse(pager.Before);
            beforeValue -= 1;
            pager.Before = null;
            pager.After = beforeValue.ToString();
        }
        else if (pager.After != null)
        {
            var afterValue = int.Parse(pager.After);
            afterValue += 1;
            pager.After = null;
            pager.Before = afterValue.ToString();
        }

        var options = new ContainedItemOptions { Status = ContentsStatus.Latest };

        if (!string.IsNullOrEmpty(partName))
        {
            var container = await _contentManager.GetAsync(containerId, VersionOptions.Latest);

            if (container == null)
            {
                return NotFound();
            }

            var definition = await _contentDefinitionManager.GetTypeDefinitionAsync(container.ContentType);
            var listPart = definition?.GetListPart(partName);

            if (listPart == null)
            {
                return NotFound();
            }

            options.ListPartName = listPart.GetFilterName();
        }

        // Include draft items.
        var pageOfContentItems = (await _containerService.QueryContainedItemsAsync(
            containerId,
            true,
            pager,
            options))
            .ToList();

        if (pageOfContentItems == null || pageOfContentItems.Count == 0)
        {
            return NotFound();
        }

        foreach (var pagedContentItem in pageOfContentItems)
        {
            if (!await _authorizationService.AuthorizeAsync(User, CommonPermissions.PublishContent, pagedContentItem))
            {
                return Forbid();
            }
        }

        if (!pageOfContentItems.First().TryGet<ContainedPart>(out var containedPart))
        {
            return NotFound();
        }

        var currentOrderOfFirstItem = containedPart.Order;

        var contentItem = pageOfContentItems[oldIndex];

        pageOfContentItems.Remove(contentItem);
        pageOfContentItems.Insert(newIndex, contentItem);

        await _containerService.UpdateContentItemOrdersAsync(pageOfContentItems, currentOrderOfFirstItem);

        return Ok();
    }
}
