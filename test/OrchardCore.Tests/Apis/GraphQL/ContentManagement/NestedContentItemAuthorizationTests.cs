using OrchardCore.Apis.GraphQL;
using OrchardCore.ContentFields.Fields;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Records;
using OrchardCore.Contents.Security;
using OrchardCore.Security.Permissions;
using OrchardCore.Tests.Apis.Context;
using ISession = YesSql.ISession;
using CommonPermissions = OrchardCore.Contents.CommonPermissions;

namespace OrchardCore.Tests.Apis.GraphQL;

public class NestedContentItemAuthorizationTests
{
    [Fact]
    public async Task ContentPickerField_WithViewContentPermission_ReturnsPickedItems()
    {
        using var context = CreateContext(GraphQLPermissions.ExecuteGraphQL, CommonPermissions.ViewContent);
        await context.InitializeAsync();

        var blogContentItemId = await PickBlogInBlogPostAsync(context);

        var result = await context.GraphQLClient.Content
            .Query("blogPost { related { contentItems { contentItemId } } }");

        var items = result["data"]["blogPost"][0]["related"]["contentItems"].AsArray();
        Assert.Single(items, node => node["contentItemId"].ToString() == blogContentItemId);
    }

    [Fact]
    public async Task ContentPickerField_WithoutViewPermissionOnPickedItem_FiltersPickedItems()
    {
        using var context = CreateContext(GraphQLPermissions.ExecuteGraphQL, CreateViewPermission("BlogPost"));
        await context.InitializeAsync();

        await PickBlogInBlogPostAsync(context);

        var result = await context.GraphQLClient.Content
            .Query("blogPost { related { contentItems { contentItemId } } }");

        Assert.NotEmpty(result["data"]["blogPost"].AsArray());
        Assert.Empty(result["data"]["blogPost"][0]["related"]["contentItems"].AsArray());
    }

    [Fact]
    public async Task ListPart_WithViewContentPermission_ReturnsContainedItems()
    {
        using var context = CreateContext(GraphQLPermissions.ExecuteGraphQL, CommonPermissions.ViewContent);
        await context.InitializeAsync();

        var result = await context.GraphQLClient.Content
            .Query("blog { list { contentItems { contentItemId } } }");

        Assert.NotEmpty(result["data"]["blog"][0]["list"]["contentItems"].AsArray());
    }

    [Fact]
    public async Task ListPart_WithoutViewPermissionOnContainedItems_FiltersContainedItems()
    {
        using var context = CreateContext(GraphQLPermissions.ExecuteGraphQL, CreateViewPermission("Blog"));
        await context.InitializeAsync();

        var result = await context.GraphQLClient.Content
            .Query("blog { list { contentItems { contentItemId } } }");

        Assert.NotEmpty(result["data"]["blog"].AsArray());
        Assert.Empty(result["data"]["blog"][0]["list"]["contentItems"].AsArray());
    }

    [Fact]
    public async Task ContainedPart_WithoutViewPermissionOnList_ReturnsNullListContentItem()
    {
        using var context = CreateContext(GraphQLPermissions.ExecuteGraphQL, CreateViewPermission("BlogPost"));
        await context.InitializeAsync();

        var result = await context.GraphQLClient.Content
            .Query("blogPost { blog { listContentItemId listContentItem { contentItemId } } }");

        var blog = result["data"]["blogPost"][0]["blog"];
        Assert.False(string.IsNullOrEmpty(blog["listContentItemId"]?.ToString()));
        Assert.Null(blog["listContentItem"]);
    }

    [Fact]
    public async Task TaxonomyField_WithoutViewPermissionOnTaxonomy_ReturnsNullTaxonomyAndTerms()
    {
        using var context = CreateContext(GraphQLPermissions.ExecuteGraphQL, CreateViewPermission("BlogPost"));
        await context.InitializeAsync();

        var result = await context.GraphQLClient.Content
            .Query("blogPost { category { taxonomyContentItemId taxonomyContentItem { contentItemId } termContentItems { contentItemId } } }");

        var category = result["data"]["blogPost"][0]["category"];
        Assert.False(string.IsNullOrEmpty(category["taxonomyContentItemId"]?.ToString()));
        Assert.Null(category["taxonomyContentItem"]);
        Assert.Null(category["termContentItems"]);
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

    private static Permission CreateViewPermission(string contentType)
    {
        return ContentTypePermissionsHelper.CreateDynamicPermissionOf(CommonPermissions.ViewContent.Name, contentType);
    }

    private static async Task<string> PickBlogInBlogPostAsync(SiteContext context)
    {
        string blogContentItemId = null;

        await context.UsingTenantScopeAsync(async scope =>
        {
            var contentDefinitionManager = scope.ServiceProvider.GetRequiredService<IContentDefinitionManager>();

            await contentDefinitionManager.AlterPartDefinitionAsync("BlogPost", part => part
                .WithField("Related", field => field.OfType("ContentPickerField")));
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var session = scope.ServiceProvider.GetRequiredService<ISession>();
            var contentManager = scope.ServiceProvider.GetRequiredService<IContentManager>();

            var blog = await session.Query<ContentItem, ContentItemIndex>(x => x.ContentType == "Blog" && x.Published).FirstOrDefaultAsync();
            var blogPost = await session.Query<ContentItem, ContentItemIndex>(x => x.ContentType == "BlogPost" && x.Published).FirstOrDefaultAsync();

            blogPost.Alter<ContentPart>("BlogPost", part => part
                .Alter<ContentPickerField>("Related", field => field.ContentItemIds = [blog.ContentItemId]));

            await contentManager.UpdateAsync(blogPost);

            blogContentItemId = blog.ContentItemId;
        });

        return blogContentItemId;
    }
}
