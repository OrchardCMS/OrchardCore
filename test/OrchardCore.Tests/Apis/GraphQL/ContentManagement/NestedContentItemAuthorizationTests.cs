using OrchardCore.Apis.GraphQL;
using OrchardCore.ContentFields.Fields;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Settings;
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

    // Regression test for GHSA-36gf-w2x4-g8mm.
    [Fact]
    public async Task ContentPickerField_PrivateMemoPickedInViewableArticle_DoesNotReturnMemo()
    {
        using var context = CreateContext(
            GraphQLPermissions.ExecuteGraphQL,
            CommonPermissions.ViewOwnContent,
            CreateViewPermission("Article"));
        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var contentDefinitionManager = scope.ServiceProvider.GetRequiredService<IContentDefinitionManager>();

            await contentDefinitionManager.AlterTypeDefinitionAsync("PrivateMemo", type => type.Creatable().Securable());
            await contentDefinitionManager.AlterTypeDefinitionAsync("Article", type => type.Creatable().Securable().WithPart("Article"));
            await contentDefinitionManager.AlterPartDefinitionAsync("Article", part => part
                .WithField("Related", field => field.OfType(nameof(ContentPickerField))));
        });

        string articleId = null;
        string memoId = null;
        string viewableArticleId = null;

        await context.UsingTenantScopeAsync(async scope =>
        {
            var contentManager = scope.ServiceProvider.GetRequiredService<IContentManager>();

            var memo = await contentManager.NewAsync("PrivateMemo");
            memo.DisplayText = "Private memo";
            memo.Owner = "another-user-id";
            await contentManager.CreateAsync(memo, VersionOptions.Published);

            var viewableArticle = await contentManager.NewAsync("Article");
            viewableArticle.DisplayText = "Viewable article";
            viewableArticle.Owner = "another-user-id";
            await contentManager.CreateAsync(viewableArticle, VersionOptions.Published);

            var article = await contentManager.NewAsync("Article");
            article.DisplayText = "Article";
            article.Owner = "another-user-id";
            article.Alter<ContentPart>("Article", part => part
                .Alter<ContentPickerField>("Related", field => field.ContentItemIds = [memo.ContentItemId, viewableArticle.ContentItemId]));
            await contentManager.CreateAsync(article, VersionOptions.Published);

            memoId = memo.ContentItemId;
            viewableArticleId = viewableArticle.ContentItemId;
            articleId = article.ContentItemId;
        });

        var result = await context.GraphQLClient.Content
            .Query($"article(where: {{ contentItemId: \"{articleId}\" }}) {{ related {{ contentItems {{ contentItemId displayText }} }} }}");

        // The picked article is still returned, so that the field is filtered per item.
        var article = Assert.Single(result["data"]["article"].AsArray());
        var item = Assert.Single(article["related"]["contentItems"].AsArray());
        Assert.Equal(viewableArticleId, item["contentItemId"].ToString());
        Assert.DoesNotContain(memoId, result.ToString());
        Assert.DoesNotContain("Private memo", result.ToString());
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
        var template = ContentTypePermissionsHelper.ConvertToDynamicPermission(CommonPermissions.ViewContent);

        return ContentTypePermissionsHelper.CreateDynamicPermission(template, contentType);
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
