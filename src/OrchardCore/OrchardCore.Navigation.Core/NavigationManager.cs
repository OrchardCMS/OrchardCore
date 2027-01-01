using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;
using OrchardCore.Mvc.Utilities;
using OrchardCore.Security.Permissions;

namespace OrchardCore.Navigation;

public class NavigationManager : INavigationManager
{
    private readonly IEnumerable<INavigationProvider> _navigationProviders;
    private readonly ILogger _logger;
    private readonly IUrlHelperFactory _urlHelperFactory;
    private readonly IAuthorizationService _authorizationService;

    private IUrlHelper _urlHelper;

    public NavigationManager(
        IEnumerable<INavigationProvider> navigationProviders,
        ILogger<NavigationManager> logger,
        IUrlHelperFactory urlHelperFactory,
        IAuthorizationService authorizationService)
    {
        _navigationProviders = navigationProviders;
        _logger = logger;
        _urlHelperFactory = urlHelperFactory;
        _authorizationService = authorizationService;
    }

    public async Task<IEnumerable<MenuItem>> BuildMenuAsync(string name, ActionContext actionContext)
    {
        var builder = new NavigationBuilder();

        // Processes all navigation builders to create a flat list of menu items.
        // If a navigation builder fails, it is ignored.
        foreach (var navigationProvider in _navigationProviders)
        {
            try
            {
                await navigationProvider.BuildNavigationAsync(name, builder);
            }
            catch (Exception e)
            {
                _logger.LogError(e, "An exception occurred while building the menu '{MenuName}'", name);
            }
        }

        var menuItems = builder.Build();

        // Merge all menu hierarchies into a single one.
        Merge(menuItems);

        // Remove unauthorized menu items. Many items require the same permissions, each one is only checked once.
        menuItems = await AuthorizeAsync(menuItems, actionContext.HttpContext.User, []);

        // Compute Url and RouteValues properties to Href.
        menuItems = ComputeHref(menuItems, actionContext);

        // Keep only menu items with an Href, or that have child items with an Href.
        menuItems = Reduce(menuItems);

        // Add breadcrumbs-like classes to each node.
        AddNavigationClasses(menuItems, "oc-navigation-" + name.HtmlClassify(separator: '_'));

        return menuItems;
    }

    /// <summary>
    /// Mutates a list of <see cref="MenuItem"/> into a hierarchy.
    /// </summary>
    private static void Merge(List<MenuItem> items)
    {
        // Use two cursors to find all similar captions. If the same caption is represented
        // by multiple menu items, try to merge it recursively.
        for (var i = 0; i < items.Count; i++)
        {
            var source = items[i];
            var merged = false;
            string inheritedPosition = null;
            string inheritedGroupId = null;
            List<string> inheritedGroupClasses = null;

            for (var j = items.Count - 1; j > i; j--)
            {
                var cursor = items[j];

                // A match is found, add all its items to the source.
                if (string.Equals(cursor.Text.Name, source.Text.Name, StringComparison.OrdinalIgnoreCase))
                {
                    merged = true;
                    foreach (var child in cursor.Items)
                    {
                        source.Items.Add(child);
                    }

                    items.RemoveAt(j);

                    // If the item to merge is more authoritative then use its values.
                    if (cursor.Priority > source.Priority)
                    {
                        CopyProperties(source, cursor);
                        inheritedPosition = null;
                        inheritedGroupId = null;
                        inheritedGroupClasses = null;
                    }
                    else if (cursor.Priority == source.Priority)
                    {
                        // Fallback to preserve links and keep the pre-Priority Position rule.
                        var cursorHasLink = HasLink(cursor);
                        var sourceHasLink = HasLink(source);

                        if (cursorHasLink && !sourceHasLink)
                        {
                            RecordGroupMetadata(source, ref inheritedPosition, ref inheritedGroupId, ref inheritedGroupClasses);
                            CopyProperties(source, cursor);
                        }
                        else if (sourceHasLink && !cursorHasLink)
                        {
                            RecordGroupMetadata(cursor, ref inheritedPosition, ref inheritedGroupId, ref inheritedGroupClasses);
                        }
                        else if (cursor.Position != null && source.Position == null)
                        {
                            CopyProperties(source, cursor);
                        }
                    }
                }
            }

            // Apply deferred group metadata after all equal-priority links have been resolved.
            source.Position ??= inheritedPosition;

            // Keep a built-in group's Id only when the winning link has no Id or is a custom admin menu node.
            if (!string.IsNullOrEmpty(inheritedGroupId) && (string.IsNullOrEmpty(source.Id) || source.MenuName is not null))
            {
                source.Id = inheritedGroupId;
            }

            if (inheritedGroupClasses is not null)
            {
                foreach (var className in inheritedGroupClasses)
                {
                    if (!source.Classes.Contains(className))
                    {
                        source.Classes.Add(className);
                    }
                }
            }

            // If some items have been merged, apply recursively.
            if (merged)
            {
                Merge(source.Items);
            }
        }
    }

    private static void RecordGroupMetadata(
        MenuItem group,
        ref string inheritedPosition,
        ref string inheritedGroupId,
        ref List<string> inheritedGroupClasses)
    {
        inheritedPosition ??= group.Position;

        // Ignore generated Ids from custom admin menu nodes (which set MenuName).
        if (group.MenuName is null && string.IsNullOrEmpty(inheritedGroupId) && !string.IsNullOrEmpty(group.Id))
        {
            inheritedGroupId = group.Id;
        }

        if (group.Classes.Count > 0)
        {
            inheritedGroupClasses ??= [];
            foreach (var className in group.Classes)
            {
                if (!inheritedGroupClasses.Contains(className))
                {
                    inheritedGroupClasses.Add(className);
                }
            }
        }
    }

    private static void CopyProperties(MenuItem target, MenuItem source)
    {
        target.Culture = source.Culture;
        target.Href = source.Href;
        target.Id = source.Id;
        target.MenuName = source.MenuName;
        target.LinkToFirstChild = source.LinkToFirstChild;
        target.LocalNav = source.LocalNav;
        target.Position = source.Position;
        target.Priority = source.Priority;
        target.Resource = source.Resource;
        target.RouteValues = source.RouteValues;
        target.Text = source.Text;
        target.Url = source.Url;
        target.Target = source.Target;

        target.Permissions.Clear();
        target.Permissions.AddRange(source.Permissions);

        target.Classes.Clear();
        target.Classes.AddRange(source.Classes);
    }

    private static bool HasLink(MenuItem item)
        => item.RouteValues?.Count > 0 || (!string.IsNullOrEmpty(item.Url) && item.Url != "#");

    /// <summary>
    /// Computes the <see cref="MenuItem.Href"/> properties based on <see cref="MenuItem.Url"/>
    /// and <see cref="MenuItem.RouteValues"/> values.
    /// </summary>
    private List<MenuItem> ComputeHref(List<MenuItem> menuItems, ActionContext actionContext)
    {
        foreach (var menuItem in menuItems)
        {
            menuItem.Href = GetUrl(menuItem.Url, menuItem.RouteValues, actionContext);
            menuItem.Items = ComputeHref(menuItem.Items, actionContext);
        }

        return menuItems;
    }

    /// <summary>
    /// Gets the url.from a menu item url a routeValueDictionary and an actionContext.
    /// </summary>
    /// <param name="menuItemUrl"></param>
    /// <param name="routeValueDictionary"></param>
    /// <param name="actionContext"></param>
    /// <returns></returns>
    private string GetUrl(string menuItemUrl, RouteValueDictionary routeValueDictionary, ActionContext actionContext)
    {
        if (routeValueDictionary?.Count > 0)
        {
            _urlHelper ??= _urlHelperFactory.GetUrlHelper(actionContext);

            return _urlHelper.RouteUrl(new UrlRouteContext { Values = routeValueDictionary });
        }

        if (string.IsNullOrEmpty(menuItemUrl))
        {
            return "#";
        }

        if (menuItemUrl[0] == '/' || menuItemUrl.Contains("://"))
        {
            // Return the unescaped url and let the browser generate all uri components.
            return menuItemUrl;
        }

        if (menuItemUrl.StartsWith("~/", StringComparison.Ordinal))
        {
            menuItemUrl = menuItemUrl[2..];
        }

        // Use the unescaped 'Value' to not encode some possible reserved delimiters.
        return actionContext.HttpContext.Request.PathBase.Add($"/{menuItemUrl}").Value;
    }

    /// <summary>
    /// Updates the items by checking for permissions.
    /// </summary>
    private async Task<List<MenuItem>> AuthorizeAsync(IEnumerable<MenuItem> items, ClaimsPrincipal user, Dictionary<(Permission Permission, object Resource), bool> authorizations)
    {
        var filtered = new List<MenuItem>();
        foreach (var item in items)
        {
            // TODO: Attach actual user and remove this clause.
            if (user == null)
            {
                filtered.Add(item);
            }
            else if (item.Permissions.Count == 0)
            {
                filtered.Add(item);
            }
            else
            {
                // When multiple permissions are supplied all permissions must be authorized.
                var isAuthorized = true;
                foreach (var permission in item.Permissions)
                {
                    if (!authorizations.TryGetValue((permission, item.Resource), out var isPermissionAuthorized))
                    {
                        isPermissionAuthorized = await _authorizationService.AuthorizeAsync(user, permission, item.Resource);
                        authorizations[(permission, item.Resource)] = isPermissionAuthorized;
                    }

                    if (!isPermissionAuthorized)
                    {
                        isAuthorized = false;
                        break;
                    }
                }

                if (isAuthorized)
                {
                    filtered.Add(item);
                }
                else
                {
                    // The child items of an unauthorized item are removed with it.
                    continue;
                }
            }

            // Process child items.
            item.Items = await AuthorizeAsync(item.Items, user, authorizations);
        }

        return filtered;
    }

    /// <summary>
    /// Retains only menu items with an Href, or that have child items with an Href.
    /// </summary>
    private static List<MenuItem> Reduce(IEnumerable<MenuItem> items)
    {
        var filtered = items.ToList();
        foreach (var item in items)
        {
            if (!HasHrefOrChildHref(item))
            {
                filtered.Remove(item);
            }

            item.Items = Reduce(item.Items);
        }

        return filtered;
    }

    private static bool HasHrefOrChildHref(MenuItem item)
    {
        if (item.Href != "#")
        {
            return true;
        }

        return item.Items.Any(HasHrefOrChildHref);
    }
    
    private static void AddNavigationClasses(List<MenuItem> menuItems, string classPrefix)
    {
        foreach (var menuItem in menuItems)
        {
            var className = $"{classPrefix}-{menuItem.Text.Name.HtmlClassify(separator: '_')}";
            menuItem.Classes.Add(className);
            AddNavigationClasses(menuItem.Items, className);
        }
    }
}
