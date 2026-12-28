using OrchardCore.Apis.GraphQL;
using OrchardCore.ContentManagement;
using OrchardCore.Contents.Security;
using OrchardCore.Layers.Models;
using OrchardCore.Security.Permissions;
using OrchardCore.Tests.Apis.Context;
using CommonPermissions = OrchardCore.Contents.CommonPermissions;

namespace OrchardCore.Tests.Apis.GraphQL;

public class LayersQueryAuthorizationTests
{
    [Fact]
    public async Task SiteLayers_WithViewContentPermission_ReturnsWidgets()
    {
        using var context = CreateContext(GraphQLPermissions.ExecuteGraphQL, CommonPermissions.ViewContent);
        await context.InitializeAsync();
        await CreateDraftWidgetAsync(context);

        Assert.Equal(["Footer"], await QueryWidgetsAsync(context, "PUBLISHED"));
        Assert.Equal(["Draft widget"], await QueryWidgetsAsync(context, "DRAFT"));
    }

    [Theory]
    [InlineData("PUBLISHED")]
    [InlineData("DRAFT")]
    [InlineData("LATEST")]
    [InlineData("ALL")]
    public async Task SiteLayers_WithoutViewPermissionOnWidgets_FiltersWidgets(string status)
    {
        var viewBlogPosts = ContentTypePermissionsHelper.CreateDynamicPermission(
            ContentTypePermissionsHelper.ConvertToDynamicPermission(CommonPermissions.ViewContent), "BlogPost");

        using var context = CreateContext(GraphQLPermissions.ExecuteGraphQL, viewBlogPosts);
        await context.InitializeAsync();
        await CreateDraftWidgetAsync(context);

        Assert.Empty(await QueryWidgetsAsync(context, status));
    }

    private static SiteContext CreateContext(params Permission[] permissions)
    {
        return new SiteContext()
            .WithRecipe("Blog")
            .WithPermissionsContext(new PermissionsContext
            {
                UsePermissionsContext = true,
                AuthorizedPermissions = permissions,
            });
    }

    private static Task CreateDraftWidgetAsync(SiteContext context)
    {
        return context.UsingTenantScopeAsync(async scope =>
        {
            var contentManager = scope.ServiceProvider.GetRequiredService<IContentManager>();

            var widget = await contentManager.NewAsync("RawHtml");
            widget.DisplayText = "Draft widget";
            widget.Weld(new LayerMetadata { Layer = "Always", Zone = "Footer" });

            await contentManager.CreateAsync(widget, VersionOptions.Draft);
        });
    }

    private static async Task<string[]> QueryWidgetsAsync(SiteContext context, string status)
    {
        var result = await context.GraphQLClient.Content
            .Query($"siteLayers {{ name widgets(status: {status}) {{ widget {{ displayText }} }} }}");

        var layer = Assert.Single(result["data"]["siteLayers"].AsArray(), node => node["name"].ToString() == "Always");

        return layer["widgets"].AsArray().Select(node => node["widget"]["displayText"].ToString()).ToArray();
    }
}
