using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.Contents;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.Infrastructure.Html;
using OrchardCore.Menu.Models;
using OrchardCore.Menu.Settings;
using OrchardCore.Menu.ViewModels;
using OrchardCore.Mvc.Utilities;
using OrchardCore.Security.Permissions;

namespace OrchardCore.Menu;

public class MenuShapes : ShapeTableProvider
{
    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        builder.Describe("Menu")
            .OnDisplaying(async context =>
            {
                var shape = context.Shape;
                var menu = shape.GetModel<MenuViewModel>();
                var services = context.ServiceProvider;

                // The menu is populated when the shape is rendered, so nothing is loaded when the shape is cached.
                var contentItemId = !string.IsNullOrEmpty(menu?.Alias)
                    ? await services.GetRequiredService<IContentHandleManager>().GetContentItemIdAsync(menu.Alias)
                    : menu?.ContentItemId;

                if (contentItemId == null)
                {
                    return;
                }

                shape.Classes.Add("menu");

                menu.ContentItem = await services.GetRequiredService<IContentManager>().GetAsync(contentItemId);

                if (menu.ContentItem == null)
                {
                    return;
                }

                menu.MenuName = menu.ContentItem.DisplayText;

                if (!menu.ContentItem.TryGet<MenuItemsListPart>(out var menuItemsListPart))
                {
                    return;
                }

                var differentiator = FormatName(menu.MenuName);

                if (!string.IsNullOrEmpty(differentiator))
                {
                    shape.AddAlternates(MenuAlternatesFactory.GetMenuAlternates(differentiator));
                    shape.Differentiator = differentiator;
                    shape.Classes.Add(("menu-" + differentiator).HtmlClassify());
                }

                // The other levels are created when the parent menu item is displayed.
                await AddMenuItemsAsync(shape, menuItemsListPart.MenuItems, menu, differentiator, level: 0, services);
            });

        builder.Describe("MenuItem")
            .OnDisplaying(async context =>
            {
                var shape = context.Shape;
                var menuItem = shape.GetModel<MenuItemViewModel>();

                if (menuItem.ContentItem.TryGet<MenuItemsListPart>(out var menuItemsListPart))
                {
                    await AddMenuItemsAsync(
                        shape,
                        menuItemsListPart.MenuItems,
                        menuItem.Menu,
                        shape.Differentiator,
                        menuItem.Level + 1,
                        context.ServiceProvider);
                }

                shape.AddAlternates(MenuItemAlternatesFactory.GetMenuItemAlternates(
                    menuItem.ContentItem.ContentType,
                    shape.Differentiator,
                    menuItem.Level));
            });

        builder.Describe("MenuItemLink")
            .OnDisplaying(async context =>
            {
                var shape = context.Shape;
                var menuItem = shape.GetModel<MenuItemViewModel>();
                var contentItem = menuItem.ContentItem;

                if (contentItem.TryGet<HtmlMenuItemPart>(out _))
                {
                    var contentDefinitionManager = context.ServiceProvider.GetRequiredService<IContentDefinitionManager>();
                    var contentTypeDefinition = await contentDefinitionManager.GetTypeDefinitionAsync(contentItem.ContentType);
                    var typePartDefinition = contentTypeDefinition.Parts.FirstOrDefault(
                        part => string.Equals(part.PartDefinition.Name, nameof(HtmlMenuItemPart), StringComparison.Ordinal));
                    var settings = typePartDefinition?.GetSettings<HtmlMenuItemPartSettings>() ?? new();
                    var sanitizer = context.ServiceProvider.GetRequiredService<IHtmlSanitizerService>();

                    menuItem.ContentItem = CreateSafeMenuItem(contentItem, settings.SanitizeHtml, sanitizer);
                }
                else if (contentItem.TryGet<LinkMenuItemPart>(out var linkMenuItemPart))
                {
                    var sanitizer = context.ServiceProvider.GetRequiredService<IHtmlSanitizerService>();

                    if (!IsSafeUrl(linkMenuItemPart.Url, sanitizer))
                    {
                        menuItem.ContentItem = CreateSafeLinkContentItem(contentItem);
                    }
                }

                shape.AddAlternates(MenuItemAlternatesFactory.GetMenuItemLinkAlternates(
                    contentItem.ContentType,
                    shape.Differentiator,
                    menuItem.Level));
            });

        return ValueTask.CompletedTask;
    }

    private static async Task AddMenuItemsAsync(
        Shape parent,
        IEnumerable<ContentItem> menuItems,
        MenuViewModel menu,
        string differentiator,
        int level,
        IServiceProvider services)
    {
        var contentManager = services.GetRequiredService<IContentManager>();
        var permissionService = services.GetRequiredService<IPermissionService>();
        var authorizationService = services.GetRequiredService<IAuthorizationService>();
        var user = services.GetRequiredService<IHttpContextAccessor>().HttpContext?.User;

        foreach (var contentItem in menuItems)
        {
            if (await ShouldCreateAsync(contentItem, contentManager, permissionService, authorizationService, user))
            {
                parent.Add(new Shape("MenuItem", new MenuItemViewModel
                {
                    ContentItem = contentItem,
                    Level = level,
                    Menu = menu,
                })
                {
                    Differentiator = differentiator,
                });
            }
        }
    }

    internal static bool IsSafeUrl(string url, IHtmlSanitizerService sanitizer)
    {
        if (string.IsNullOrEmpty(url))
        {
            return true;
        }

        var urlToValidate = url.Split('#', 2)[0];
        if (!Uri.TryCreate(urlToValidate, UriKind.RelativeOrAbsolute, out _))
        {
            return false;
        }

        try
        {
            urlToValidate = urlToValidate.ToUriComponents();
        }
        catch (UriFormatException)
        {
            return false;
        }

        var link = $"<a href=\"{HtmlEncoder.Default.Encode(urlToValidate)}\"></a>";
        return string.Equals(link, sanitizer.Sanitize(link), StringComparison.OrdinalIgnoreCase);
    }

    internal static ContentItem CreateSafeMenuItem(
        ContentItem menuContentItem,
        bool sanitizeHtml,
        IHtmlSanitizerService sanitizer)
    {
        var sanitizedContentItem = menuContentItem.Clone();
        sanitizedContentItem.TryGet<HtmlMenuItemPart>(out var sanitizedPart);

        if (sanitizeHtml)
        {
            sanitizedPart.Html = sanitizer.Sanitize(sanitizedPart.Html ?? string.Empty);
        }

        if (!IsSafeUrl(sanitizedPart.Url, sanitizer))
        {
            sanitizedPart.Url = string.Empty;
        }

        sanitizedPart.Apply();

        return sanitizedContentItem;
    }

    internal static ContentItem CreateSafeLinkContentItem(ContentItem contentItem)
    {
        var renderedContentItem = contentItem.Clone();
        renderedContentItem.Alter<LinkMenuItemPart>(part => part.Url = string.Empty);

        return renderedContentItem;
    }

    private static async Task<bool> ShouldCreateAsync(
        ContentItem contentItem,
        IContentManager contentManager,
        IPermissionService permissionService,
        IAuthorizationService authorizationService,
        ClaimsPrincipal user)
    {
        if (contentItem.TryGet<MenuItemPermissionPart>(out var permissionPart) &&
            permissionPart.PermissionNames is not null &&
            permissionPart.PermissionNames.Length > 0)
        {
            var permissions = await permissionService.FindByNamesAsync(permissionPart.PermissionNames);

            foreach (var permission in permissions)
            {
                if (await authorizationService.AuthorizeAsync(user, permission, contentItem))
                {
                    continue;
                }

                return false;
            }
        }

        if (contentItem.TryGet<ContentMenuItemPart>(out var menuItemPart))
        {
            string contentItemId = menuItemPart.ContentItem.Content.ContentMenuItemPart.SelectedContentItem.ContentItemIds[0];

            if (string.IsNullOrEmpty(contentItemId))
            {
                return false;
            }

            if (menuItemPart.CheckContentPermissions)
            {
                var displayItem = await contentManager.GetAsync(contentItemId, VersionOptions.Published);

                if (displayItem is null)
                {
                    return false;
                }

                await contentManager.LoadAsync(displayItem);

                if (!await authorizationService.AuthorizeAsync(user, CommonPermissions.ViewContent, displayItem))
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>
    /// Converts "foo-ba r" to "FooBaR".
    /// </summary>
    private static string FormatName(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return null;
        }

        name = name.Trim();
        var nextIsUpper = true;
        var result = new StringBuilder(name.Length);
        for (var i = 0; i < name.Length; i++)
        {
            var c = name[i];

            if (c == '-' || char.IsWhiteSpace(c))
            {
                nextIsUpper = true;
                continue;
            }

            if (nextIsUpper)
            {
                result.Append(char.ToUpperInvariant(c));
            }
            else
            {
                result.Append(c);
            }

            nextIsUpper = false;
        }

        return result.ToString();
    }
}
