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
using OrchardCore.DisplayManagement.Shapes;
using OrchardCore.Infrastructure.Html;
using OrchardCore.Menu.Models;
using OrchardCore.Menu.Settings;
using OrchardCore.Mvc.Utilities;
using OrchardCore.Security.Permissions;

namespace OrchardCore.Menu;

public class MenuShapes : ShapeTableProvider
{
    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        builder.Describe("Menu")
            .OnProcessing(async context =>
            {
                var menu = context.Shape;

                // Menu population is executed when processing the shape so that its value
                // can be cached. IShapeDisplayEvents is called before the ShapeDescriptor
                // events and thus this code can be cached.

                var shapeFactory = context.ServiceProvider.GetRequiredService<IShapeFactory>();
                var contentManager = context.ServiceProvider.GetRequiredService<IContentManager>();
                var handleManager = context.ServiceProvider.GetRequiredService<IContentHandleManager>();

                var contentItemId = menu.TryGetProperty("Alias", out object alias) && alias != null
                    ? await handleManager.GetContentItemIdAsync(alias.ToString())
                    : menu.TryGetProperty("ContentItemId", out object id)
                        ? id.ToString()
                        : null;

                if (contentItemId == null)
                {
                    return;
                }

                menu.Classes.Add("menu");

                var menuContentItem = await contentManager.GetAsync(contentItemId);

                if (menuContentItem == null)
                {
                    return;
                }

                menu.Properties["ContentItem"] = menuContentItem;

                menu.Properties["MenuName"] = menuContentItem.DisplayText;

                if (!menuContentItem.TryGet<MenuItemsListPart>(out var menuItemsListPart))
                {
                    return;
                }

                var menuItems = menuItemsListPart.MenuItems;

                var differentiator = FormatName(menu.GetProperty<string>("MenuName"));

                if (!string.IsNullOrEmpty(differentiator))
                {
                    // Get cached alternate and add it efficiently
                    var cachedAlternates = MenuAlternatesFactory.GetMenuAlternates(differentiator);
                    menu.Metadata.Alternates.AddRange(cachedAlternates);
                    menu.Metadata.Differentiator = differentiator;
                    menu.Classes.Add(("menu-" + differentiator).HtmlClassify());
                }

                // The first level of menu item shapes is created.
                // Each other level is created when the menu item is displayed.

                var permissionService = context.ServiceProvider.GetRequiredService<IPermissionService>();
                var httpContextAccessor = context.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
                var authorizationService = context.ServiceProvider.GetRequiredService<IAuthorizationService>();

                foreach (var contentItem in menuItems)
                {
                    if (!await ShouldCreateAsync(contentItem, contentManager, permissionService, authorizationService, httpContextAccessor.HttpContext?.User))
                    {
                        continue;
                    }

                    var shape = await shapeFactory.CreateAsync("MenuItem", Arguments.From(new MenuItemArguments
                    {
                        ContentItem = contentItem,
                        Level = 0,
                        Menu = menu,
                    }));

                    shape.Metadata.Differentiator = differentiator;

                    // Don't use Items.Add() or the collection won't be sorted
                    await ((Shape)menu).AddAsync(shape);
                }
            });

        builder.Describe("MenuItem")
            .OnDisplaying(async context =>
            {
                var menuItem = context.Shape;
                var menuContentItem = menuItem.GetProperty<ContentItem>("ContentItem");
                var menu = menuItem.GetProperty<IShape>("Menu");
                var level = menuItem.GetProperty<int>("Level");
                var differentiator = menuItem.Metadata.Differentiator;

                var shapeFactory = context.ServiceProvider.GetRequiredService<IShapeFactory>();

                if (menuContentItem.TryGet<MenuItemsListPart>(out var menuItemsListPart))
                {
                    var permissionService = context.ServiceProvider.GetRequiredService<IPermissionService>();
                    var httpContextAccessor = context.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
                    var authorizationService = context.ServiceProvider.GetRequiredService<IAuthorizationService>();
                    var contentManager = context.ServiceProvider.GetRequiredService<IContentManager>();
                    var menuItems = menuItemsListPart.MenuItems;

                    foreach (var contentItem in menuItems)
                    {
                        if (!await ShouldCreateAsync(contentItem, contentManager, permissionService, authorizationService, httpContextAccessor.HttpContext?.User))
                        {
                            continue;
                        }

                        var shape = await shapeFactory.CreateAsync("MenuItem", Arguments.From(new MenuItemArguments
                        {
                            ContentItem = contentItem,
                            Level = level + 1,
                            Menu = menu,
                        }));

                        shape.Metadata.Differentiator = differentiator;

                        // Don't use Items.Add() or the collection won't be sorted
                        await menuItem.AddAsync(shape);
                    }
                }

                // Get cached alternates and add them efficiently
                var cachedAlternates = MenuItemAlternatesFactory.GetMenuItemAlternates(
                    menuContentItem.ContentItem.ContentType,
                    differentiator,
                    level);

                menuItem.Metadata.Alternates.AddRange(cachedAlternates);
            });

        builder.Describe("MenuItemLink")
            .OnDisplaying(async displaying =>
            {
                var menuItem = displaying.Shape;
                var level = menuItem.GetProperty<int>("Level");
                var differentiator = menuItem.Metadata.Differentiator;

                var menuContentItem = menuItem.GetProperty<ContentItem>("ContentItem");

                if (menuContentItem.TryGet<HtmlMenuItemPart>(out _))
                {
                    var contentDefinitionManager = displaying.ServiceProvider.GetRequiredService<IContentDefinitionManager>();
                    var settings = await GetHtmlMenuItemPartSettingsAsync(contentDefinitionManager, menuContentItem.ContentType);
                    var htmlSanitizerService = displaying.ServiceProvider.GetRequiredService<IHtmlSanitizerService>();
                    var htmlEncoder = displaying.ServiceProvider.GetRequiredService<HtmlEncoder>();
                    menuItem.Properties["ContentItem"] = CreateSafeContentItem(
                        menuContentItem,
                        settings,
                        htmlSanitizerService,
                        htmlEncoder);
                }
                else if (menuContentItem.TryGet<LinkMenuItemPart>(out var linkMenuItemPart))
                {
                    var htmlSanitizerService = displaying.ServiceProvider.GetRequiredService<IHtmlSanitizerService>();
                    var htmlEncoder = displaying.ServiceProvider.GetRequiredService<HtmlEncoder>();

                    if (!IsSafeUrl(linkMenuItemPart.Url, htmlSanitizerService, htmlEncoder))
                    {
                        menuItem.Properties["ContentItem"] = CreateSafeLinkContentItem(menuContentItem);
                    }
                }

                // Get cached alternates and add them efficiently
                var cachedAlternates = MenuItemAlternatesFactory.GetMenuItemLinkAlternates(
                    menuContentItem.ContentItem.ContentType,
                    differentiator,
                    level);

                menuItem.Metadata.Alternates.AddRange(cachedAlternates);
            });

        return ValueTask.CompletedTask;
    }

    internal static async Task<HtmlMenuItemPartSettings> GetHtmlMenuItemPartSettingsAsync(
        IContentDefinitionManager contentDefinitionManager,
        string contentType)
    {
        var contentTypeDefinition = await contentDefinitionManager.GetTypeDefinitionAsync(contentType);
        var typePartDefinition = contentTypeDefinition?.Parts.FirstOrDefault(part =>
            string.Equals(
                part.PartDefinition.Name,
                nameof(HtmlMenuItemPart),
                StringComparison.Ordinal));

        return typePartDefinition?.GetSettings<HtmlMenuItemPartSettings>() ?? new();
    }

    internal static ContentItem CreateSafeContentItem(
        ContentItem contentItem,
        HtmlMenuItemPartSettings settings,
        IHtmlSanitizerService htmlSanitizerService,
        HtmlEncoder htmlEncoder)
    {
        var renderedContentItem = contentItem.Clone();

        renderedContentItem.Alter<HtmlMenuItemPart>(part =>
        {
            if (settings.SanitizeHtml)
            {
                part.Html = htmlSanitizerService.Sanitize(part.Html);
            }

            if (!IsSafeUrl(part.Url, htmlSanitizerService, htmlEncoder))
            {
                part.Url = string.Empty;
            }
        });

        return renderedContentItem;
    }

    internal static ContentItem CreateSafeLinkContentItem(ContentItem contentItem)
    {
        var renderedContentItem = contentItem.Clone();

        renderedContentItem.Alter<LinkMenuItemPart>(part => part.Url = string.Empty);

        return renderedContentItem;
    }

    internal static bool IsSafeUrl(
        string url,
        IHtmlSanitizerService htmlSanitizerService,
        HtmlEncoder htmlEncoder)
    {
        if (string.IsNullOrEmpty(url))
        {
            return true;
        }

        if (!Uri.TryCreate(url, UriKind.RelativeOrAbsolute, out _))
        {
            return false;
        }

        // The sanitizer removes the href attribute when the URL scheme is not allowed. Only its presence
        // is checked since the sanitizer may serialize an allowed URL differently than it was authored.
        var sanitizedLink = htmlSanitizerService.Sanitize($"<a href=\"{htmlEncoder.Encode(url)}\"></a>");

        return sanitizedLink.Contains(" href=", StringComparison.OrdinalIgnoreCase);
    }

    private async static Task<bool> ShouldCreateAsync(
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
                result.Append(c.ToString().ToUpper());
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

[GenerateArguments]
internal sealed partial class MenuItemArguments
{
    public ContentItem ContentItem { get; set; }
    public int Level { get; set; }
    public IShape Menu { get; set; }
}
