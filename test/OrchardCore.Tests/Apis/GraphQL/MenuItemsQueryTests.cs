using System.Text.Json.Nodes;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.Menu.Models;
using OrchardCore.Menu.Settings;
using OrchardCore.Tests.Apis.Context;

namespace OrchardCore.Tests.Apis.GraphQL;

public class MenuItemsQueryTests
{
    private const string UnsafeHtml = "<b>Safe</b><img src=\"x.png\" onerror=\"alert(1)\">";

    [Fact]
    public async Task MenuItems_UnsafeContent_IsSanitized()
    {
        using var context = new BlogContext();
        await context.InitializeAsync();
        await CreateMenuAsync(context);

        var menuItems = await QueryMenuItemsAsync(context);

        Assert.Equal(string.Empty, menuItems[0]["linkMenuItem"]["url"].ToString());
        Assert.Equal("/search?q=a+b", menuItems[1]["linkMenuItem"]["url"].ToString());
        Assert.Equal(string.Empty, menuItems[2]["htmlMenuItem"]["url"].ToString());
        Assert.Contains("<b>Safe</b>", menuItems[2]["htmlMenuItem"]["html"].ToString());
        Assert.DoesNotContain("onerror", menuItems[2]["htmlMenuItem"]["html"].ToString());
        Assert.Null(menuItems[3]["htmlMenuItem"]["url"]);
        Assert.Null(menuItems[3]["htmlMenuItem"]["html"]);
    }

    [Fact]
    public async Task MenuItems_SanitizationDisabled_ReturnsAuthoredHtml()
    {
        using var context = new BlogContext();
        await context.InitializeAsync();
        await CreateMenuAsync(context);

        await context.UsingTenantScopeAsync(async scope =>
        {
            var contentDefinitionManager = scope.ServiceProvider.GetRequiredService<IContentDefinitionManager>();

            await contentDefinitionManager.AlterTypeDefinitionAsync("HtmlMenuItem", type => type
                .WithPart(nameof(HtmlMenuItemPart), part => part.WithSettings(new HtmlMenuItemPartSettings { SanitizeHtml = false })));
        });

        var menuItems = await QueryMenuItemsAsync(context);

        Assert.Equal(UnsafeHtml, menuItems[2]["htmlMenuItem"]["html"].ToString());

        // The scheme of the URL is always checked.
        Assert.Equal(string.Empty, menuItems[2]["htmlMenuItem"]["url"].ToString());
    }

    private static Task CreateMenuAsync(SiteContext context)
    {
        return context.UsingTenantScopeAsync(async scope =>
        {
            var contentManager = scope.ServiceProvider.GetRequiredService<IContentManager>();

            var menu = await contentManager.NewAsync("Menu");
            menu.DisplayText = "Test menu";

            var menuItems = new List<ContentItem>
            {
                await NewLinkAsync("javascript:alert(1)"),
                await NewLinkAsync("/search?q=a+b"),
                await NewHtmlAsync("javascript:alert(1)", UnsafeHtml),
                await NewHtmlAsync(null, null),
            };

            menu.Alter<MenuItemsListPart>(part => part.MenuItems = menuItems);

            await contentManager.CreateAsync(menu, VersionOptions.Published);

            async Task<ContentItem> NewLinkAsync(string url)
            {
                var contentItem = await contentManager.NewAsync("LinkMenuItem");
                contentItem.Alter<LinkMenuItemPart>(part => part.Url = url);

                return contentItem;
            }

            async Task<ContentItem> NewHtmlAsync(string url, string html)
            {
                var contentItem = await contentManager.NewAsync("HtmlMenuItem");
                contentItem.Alter<HtmlMenuItemPart>(part =>
                {
                    part.Url = url;
                    part.Html = html;
                });

                return contentItem;
            }
        });
    }

    private static async Task<JsonArray> QueryMenuItemsAsync(SiteContext context)
    {
        var result = await context.GraphQLClient.Content
            .Query("""
                menu(where: { displayText: "Test menu" }) {
                    menuItemsList {
                        menuItems {
                            ... on LinkMenuItem { linkMenuItem { url } }
                            ... on HtmlMenuItem { htmlMenuItem { url html } }
                        }
                    }
                }
                """);

        return Assert.Single(result["data"]["menu"].AsArray())["menuItemsList"]["menuItems"].AsArray();
    }
}
