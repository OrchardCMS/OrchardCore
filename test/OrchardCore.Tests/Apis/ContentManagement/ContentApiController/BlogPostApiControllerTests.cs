using System.Text.Json.Nodes;
using OrchardCore.Autoroute.Core.Indexes;
using OrchardCore.Autoroute.Models;
using OrchardCore.BackgroundTasks;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Records;
using OrchardCore.Lists.Models;
using OrchardCore.PublishLater.Models;
using OrchardCore.PublishLater.Services;
using OrchardCore.Security.Permissions;
using OrchardCore.Taxonomies.Fields;
using OrchardCore.Tests.Apis.Context;
using ISession = YesSql.ISession;

namespace OrchardCore.Tests.Apis.ContentManagement.ContentApiController;

public class BlogPostApiControllerTests
{
    [Fact]
    public async Task Create_DraftOfExistingContentItem_Succeeds()
    {
        using var context = new BlogPostApiControllerContext();

        await context.InitializeAsync();

        context.BlogPost.Latest = false;
        context.BlogPost.Published = true; // Deliberately set these incorrectly.

        // Act
        var content = await context.Client.PostAsJsonAsync("api/content?draft=true", context.BlogPost);
        var draftContentItem = await content.Content.ReadAsAsync<ContentItem>();

        // Test
        Assert.True(draftContentItem.Latest);
        Assert.False(draftContentItem.Published);
    }

    [Fact]
    public async Task Create_PublishExistingContentItem_Succeeds()
    {
        using var context = new BlogPostApiControllerContext();

        // Setup
        await context.InitializeAsync();

        context.BlogPost.Latest = false;
        context.BlogPost.Published = false; // Deliberately set these incorrectly.

        // Act
        var content = await context.Client.PostAsJsonAsync("api/content", context.BlogPost);
        var draftContentItem = await content.Content.ReadAsAsync<ContentItem>();

        // Test
        Assert.True(draftContentItem.Latest);
        Assert.True(draftContentItem.Published);
    }

    [Fact]
    public async Task Only_CreateTwoContentItemRecordsForExistingContentItem_Succeeds()
    {
        using var context = new BlogPostApiControllerContext();

        // Setup
        await context.InitializeAsync();

        context.BlogPost.Latest = false;
        context.BlogPost.Published = false; // Deliberately set these incorrectly.

        // Act
        await context.Client.PostAsJsonAsync("api/content", context.BlogPost);

        // Test
        await context.UsingTenantScopeAsync(async scope =>
        {
            var session = scope.ServiceProvider.GetRequiredService<ISession>();
            var blogPosts = await session.Query<ContentItem, ContentItemIndex>(x =>
                x.ContentType == "BlogPost").ListAsync();

            Assert.Equal(2, blogPosts.Count);
        });
    }

    [Fact]
    public async Task Create_DraftOfNewContentItem_Succeeds()
    {
        using var context = new BlogPostApiControllerContext();

        // Setup
        var displayText = "some other blog post";
        await context.InitializeAsync();

        var contentItem = new ContentItem
        {
            ContentType = "BlogPost",
            DisplayText = displayText,
            Latest = true,
            Published = true, // Deliberately set these values incorrectly.
        };

        contentItem
            .Weld(new AutoroutePart
            {
                Path = "Path2",
            });

        contentItem
            .Weld(new ContainedPart
            {
                ListContentItemId = context.BlogContentItemId,
            });

        var blogFields = new ContentPart();
        blogFields
            .Weld("Categories", new TaxonomyField
            {
                TaxonomyContentItemId = context.CategoriesTaxonomyContentItemId,
            });

        blogFields
            .Weld("Tags", new TaxonomyField
            {
                TaxonomyContentItemId = context.TagsTaxonomyContentItemId,
            });

        contentItem
            .Weld("BlogPost", blogFields);

        // Act
        var content = await context.Client.PostAsJsonAsync("api/content?draft=true", contentItem);
        var draftContentItem = await content.Content.ReadAsAsync<ContentItem>();

        // Test
        Assert.True(draftContentItem.Latest);
        Assert.False(draftContentItem.Published);
        Assert.Equal(displayText, draftContentItem.DisplayText);
        Assert.NotNull(draftContentItem.GetOrCreate<AutoroutePart>());
    }

    [Fact]
    public async Task Create_PublishNewContentItem_Succeeds()
    {
        using var context = new BlogPostApiControllerContext();

        // Setup
        var displayText = "some other blog post";
        var path = "path2";
        await context.InitializeAsync();

        var contentItem = new ContentItem
        {
            ContentType = "BlogPost",
            DisplayText = displayText,
            Latest = false,
            Published = false, // Deliberately set these values incorrectly.
        };

        contentItem
            .Weld(new AutoroutePart
            {
                Path = path,
            });

        contentItem
            .Weld(new ContainedPart
            {
                ListContentItemId = context.BlogContentItemId,
            });

        var blogFields = new ContentPart();
        blogFields
            .Weld("Categories", new TaxonomyField
            {
                TaxonomyContentItemId = context.CategoriesTaxonomyContentItemId,
            });

        blogFields
            .Weld("Tags", new TaxonomyField
            {
                TaxonomyContentItemId = context.TagsTaxonomyContentItemId,
            });

        contentItem
            .Weld("BlogPost", blogFields);

        // Act
        var content = await context.Client.PostAsJsonAsync("api/content", contentItem);
        var publishedContentItem = await content.Content.ReadAsAsync<ContentItem>();

        // Test
        Assert.True(publishedContentItem.Latest);
        Assert.True(publishedContentItem.Published);
        Assert.Equal(displayText, publishedContentItem.DisplayText);
        Assert.Equal(path, publishedContentItem.GetOrCreate<AutoroutePart>()?.Path);
    }

    [Fact]
    public async Task Fail_AutoroutePathIsNotUnique_Succeeds()
    {
        using var context = new BlogPostApiControllerContext();

        // Setup
        await context.InitializeAsync();

        var contentItem = new ContentItem
        {
            ContentType = "BlogPost",
            DisplayText = "some other blog post",
            Latest = false,
            Published = false, // Deliberately set these values incorrectly.
        };

        contentItem
            .Weld(new AutoroutePart
            {
                Path = "blog/post-1", // Deliberately set to an existing path.
            });

        contentItem
            .Weld(new ContainedPart
            {
                ListContentItemId = context.BlogContentItemId,
            });

        var blogFields = new ContentPart();
        blogFields
            .Weld("Categories", new TaxonomyField
            {
                TaxonomyContentItemId = context.CategoriesTaxonomyContentItemId,
            });

        blogFields
            .Weld("Tags", new TaxonomyField
            {
                TaxonomyContentItemId = context.TagsTaxonomyContentItemId,
            });

        contentItem
            .Weld("BlogPost", blogFields);

        // Act
        var result = await context.Client.PostAsJsonAsync("api/content", contentItem);
        var problemDetails = await result.Content.ReadAsAsync<ProblemDetails>();

        // Test
        Assert.Equal(HttpStatusCode.BadRequest, result.StatusCode);
        Assert.Contains("Your permalink is already in use.", problemDetails.Detail);

        await context.UsingTenantScopeAsync(async scope =>
        {
            var session = scope.ServiceProvider.GetRequiredService<ISession>();
            var blogPosts = await session.Query<ContentItem, ContentItemIndex>(x =>
                x.ContentType == "BlogPost").ListAsync();

            Assert.Single(blogPosts);
        });
    }

    [Fact]
    public async Task Generate_UniqueAutoroutePath_Succeeds()
    {
        using var context = new BlogPostApiControllerContext();

        // Setup
        await context.InitializeAsync();

        var contentItem = new ContentItem
        {
            ContentType = "BlogPost",
            DisplayText = "some other blog post",
            Latest = false,
            Published = false, // Deliberately set these values incorrectly.
        };

        contentItem
            .Weld(new ContainedPart
            {
                ListContentItemId = context.BlogContentItemId,
            });

        var blogFields = new ContentPart();
        blogFields
            .Weld("Categories", new TaxonomyField
            {
                TaxonomyContentItemId = context.CategoriesTaxonomyContentItemId,
            });

        blogFields
            .Weld("Tags", new TaxonomyField
            {
                TaxonomyContentItemId = context.TagsTaxonomyContentItemId,
            });

        contentItem
            .Weld("BlogPost", blogFields);

        // Act
        var content = await context.Client.PostAsJsonAsync("api/content", contentItem);
        var publishedContentItem = await content.Content.ReadAsAsync<ContentItem>();

        // Test
        var blogPostContentItemIds = new List<string>
        {
            context.BlogPost.ContentItemId,
            publishedContentItem.ContentItemId,
        };

        await context.UsingTenantScopeAsync(async scope =>
        {
            var session = scope.ServiceProvider.GetRequiredService<ISession>();
            var newAutoroutePartIndex = await session
                .QueryIndex<AutoroutePartIndex>(o => o.Published && o.ContentItemId == publishedContentItem.ContentItemId)
                .FirstOrDefaultAsync();

            // The Autoroute part was not welded on, so ContentManager.NewAsync should add it
            // with an empty path and then generate a unique path from the liquid pattern.
            Assert.Equal("blog/some-other-blog-post", publishedContentItem.GetOrCreate<AutoroutePart>().Path);
        });
    }

    [Fact]
    public async Task Create_PublishExistingContentItemWithoutPublishPermission_IsForbidden()
    {
        using var context = new BlogPostApiControllerContext()
            .WithPermissionsContext(CreatePermissionsContext());

        await context.InitializeAsync();

        context.BlogPost.DisplayText = "Published without permission";

        // Act
        var response = await context.Client.PostAsJsonAsync("api/content", context.BlogPost);

        // Test
        AssertUnauthorized(response);
        await AssertSinglePublishedBlogPostAsync(context, context.BlogPost.ContentItemVersionId);
    }

    [Fact]
    public async Task Create_DraftOfExistingContentItemWithoutPublishPermission_Succeeds()
    {
        using var context = new BlogPostApiControllerContext()
            .WithPermissionsContext(CreatePermissionsContext());

        await context.InitializeAsync();

        context.BlogPost.DisplayText = "Draft without publish permission";

        // Act
        var response = await context.Client.PostAsJsonAsync("api/content?draft=true", context.BlogPost);
        var draftContentItem = await response.Content.ReadAsAsync<ContentItem>();

        // Test
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(draftContentItem.Latest);
        Assert.False(draftContentItem.Published);
    }

    [Fact]
    public async Task Create_SchedulePublicationWithoutPublishPermission_IsForbidden()
    {
        using var context = new BlogPostApiControllerContext()
            .WithPermissionsContext(CreatePermissionsContext());

        await context.InitializeAsync();
        await AddPublishLaterPartAsync(context);

        context.BlogPost.DisplayText = "Scheduled without publish permission";
        context.BlogPost.Weld(new PublishLaterPart { ScheduledPublishUtc = DateTime.UtcNow.AddDays(-1) });

        // Act
        var response = await context.Client.PostAsJsonAsync("api/content?draft=true", context.BlogPost);

        // Test
        await RunScheduledPublishingAsync(context);

        await context.UsingTenantScopeAsync(async scope =>
        {
            var contentItem = await scope.ServiceProvider.GetRequiredService<IContentManager>().GetAsync(context.BlogPost.ContentItemId);

            Assert.NotEqual("Scheduled without publish permission", contentItem.DisplayText);
        });

        AssertUnauthorized(response);
    }

    [Fact]
    public async Task Create_SchedulePublicationWithPublishPermission_Succeeds()
    {
        using var context = new BlogPostApiControllerContext()
            .WithPermissionsContext(CreatePermissionsContext(global::OrchardCore.Contents.CommonPermissions.PublishContent));

        await context.InitializeAsync();
        await AddPublishLaterPartAsync(context);

        context.BlogPost.Weld(new PublishLaterPart { ScheduledPublishUtc = DateTime.UtcNow.AddDays(1) });

        // Act
        var response = await context.Client.PostAsJsonAsync("api/content?draft=true", context.BlogPost);

        // Test
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Create_DraftWithUnchangedScheduleWithoutPublishPermission_Succeeds()
    {
        var permissions = CreatePermissionsContext(global::OrchardCore.Contents.CommonPermissions.PublishContent);

        using var context = new BlogPostApiControllerContext()
            .WithPermissionsContext(permissions);

        await context.InitializeAsync();
        await AddPublishLaterPartAsync(context);

        context.BlogPost.Weld(new PublishLaterPart { ScheduledPublishUtc = DateTime.UtcNow.AddDays(1) });

        var response = await context.Client.PostAsJsonAsync("api/content?draft=true", context.BlogPost);
        var draftContentItem = await response.Content.ReadAsAsync<ContentItem>();

        permissions.AuthorizedPermissions = CreatePermissionsContext().AuthorizedPermissions;
        draftContentItem.DisplayText = "Edited draft";

        // Act
        response = await context.Client.PostAsJsonAsync("api/content?draft=true", draftContentItem);

        // Test
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Edited draft", (await response.Content.ReadAsAsync<ContentItem>()).DisplayText);
    }

    private static async Task AddPublishLaterPartAsync(BlogPostApiControllerContext context)
    {
        await RecipeHelpers.RunRecipeAsync(context, new JsonObject
        {
            ["steps"] = new JsonArray
            {
                new JsonObject
                {
                    { "name", "feature" },
                    { "enable", new JsonArray("OrchardCore.PublishLater") },
                },
            },
        });

        await context.UsingTenantScopeAsync(scope =>
        {
            return scope.ServiceProvider.GetRequiredService<IContentDefinitionManager>()
                .AlterTypeDefinitionAsync("BlogPost", type => type.WithPart(nameof(PublishLaterPart)));
        });
    }

    private static Task RunScheduledPublishingAsync(BlogPostApiControllerContext context)
    {
        return context.UsingTenantScopeAsync(scope =>
        {
            var task = scope.ServiceProvider.GetServices<IBackgroundTask>().OfType<ScheduledPublishingBackgroundTask>().Single();

            return task.DoWorkAsync(scope.ServiceProvider, TestContext.Current.CancellationToken);
        });
    }

    [Fact]
    public async Task Create_ChangeOwnerOfExistingContentItemWithoutEditOwnerPermission_IsForbidden()
    {
        using var context = new BlogPostApiControllerContext()
            .WithPermissionsContext(CreatePermissionsContext(global::OrchardCore.Contents.CommonPermissions.PublishContent));

        await context.InitializeAsync();

        var owner = context.BlogPost.Owner;
        context.BlogPost.Owner = "another-user-id";

        // Act
        var response = await context.Client.PostAsJsonAsync("api/content?draft=true", context.BlogPost);

        // Test
        AssertUnauthorized(response);

        await context.UsingTenantScopeAsync(async scope =>
        {
            var session = scope.ServiceProvider.GetRequiredService<ISession>();
            var blogPosts = await session.Query<ContentItem, ContentItemIndex>(x => x.ContentType == "BlogPost").ListAsync();

            Assert.All(blogPosts, blogPost => Assert.Equal(owner, blogPost.Owner));
        });
    }

    [Fact]
    public async Task Create_ChangeOwnerOfExistingContentItemWithEditOwnerPermission_Succeeds()
    {
        using var context = new BlogPostApiControllerContext()
            .WithPermissionsContext(CreatePermissionsContext(global::OrchardCore.Contents.CommonPermissions.EditContentOwner));

        await context.InitializeAsync();

        context.BlogPost.Owner = "another-user-id";

        // Act
        var response = await context.Client.PostAsJsonAsync("api/content?draft=true", context.BlogPost);
        var draftContentItem = await response.Content.ReadAsAsync<ContentItem>();

        // Test
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("another-user-id", draftContentItem.Owner);
    }

    [Fact]
    public async Task Create_ExistingContentItemWithoutOwnerInPayload_KeepsOwner()
    {
        using var context = new BlogPostApiControllerContext()
            .WithPermissionsContext(CreatePermissionsContext());

        await context.InitializeAsync();

        var owner = context.BlogPost.Owner;
        Assert.False(string.IsNullOrEmpty(owner));

        // Act
        var response = await context.Client.PostAsJsonAsync("api/content?draft=true", new
        {
            context.BlogPost.ContentItemId,
            context.BlogPost.ContentType,
            DisplayText = "Partial update",
        });
        var draftContentItem = await response.Content.ReadAsAsync<ContentItem>();

        // Test
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(owner, draftContentItem.Owner);
    }

    private static PermissionsContext CreatePermissionsContext(params Permission[] permissions)
    {
        return new PermissionsContext
        {
            UsePermissionsContext = true,
            AuthorizedPermissions =
            [
                global::OrchardCore.Apis.GraphQL.GraphQLPermissions.ExecuteGraphQL,
                global::OrchardCore.Contents.CommonPermissions.AccessContentApi,
                global::OrchardCore.Contents.CommonPermissions.ViewContent,
                global::OrchardCore.Contents.CommonPermissions.EditContent,
                .. permissions,
            ],
        };
    }

    private static void AssertUnauthorized(HttpResponseMessage response)
    {
        Assert.Contains(response.StatusCode, new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden });
    }

    private static Task AssertSinglePublishedBlogPostAsync(SiteContext context, string contentItemVersionId)
    {
        return context.UsingTenantScopeAsync(async scope =>
        {
            var session = scope.ServiceProvider.GetRequiredService<ISession>();
            var blogPosts = await session.Query<ContentItem, ContentItemIndex>(x => x.ContentType == "BlogPost").ListAsync();

            // The request is rejected before a new version is saved.
            var blogPost = Assert.Single(blogPosts);
            Assert.True(blogPost.Published);
            Assert.Equal(contentItemVersionId, blogPost.ContentItemVersionId);
        });
    }
}
