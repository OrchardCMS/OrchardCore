using System.Text.Json;
using System.Text.Json.Nodes;
using OrchardCore.ContentManagement;
using OrchardCore.Contents;
using OrchardCore.Html.Models;
using OrchardCore.Indexing.Core;
using OrchardCore.Lucene;
using OrchardCore.Security.Permissions;
using OrchardCore.Tests.Apis.Context;

namespace OrchardCore.Tests.Apis.Lucene;

public class LuceneQueryTests
{
    private static readonly string s_allArticlesQuery = Uri.EscapeDataString("{ \"query\": { \"term\": { \"Content.ContentItem.ContentType\": \"Article\" } } }");

    [Fact]
    public async Task BoostingTitle_Default_HaveTitlesContainingOrchardAppearFirst()
    {
        using var context = new LuceneContext();
        await context.InitializeAsync();

        // Act
        var index = "ArticleIndex";
        // { "from": 0, "size": 2, "query": { "simple_query_string": { "analyze_wildcard": true, "fields": ["Content.ContentItem.DisplayText_Normalized^2", "Content.BodyAspect.Body"], "query": "orchard*" } } }
        var dynamicQuery = new
        {
            from = 0,
            size = 2,
            query = new
            {
                simple_query_string = new
                {
                    analyze_wildcard = true,
                    fields = new string[] { "Content.ContentItem.DisplayText.Normalized^2", "Content.BodyAspect.Body" },
                    query = "orchard*",
                },
            },
        };

        var query = JConvert.SerializeObject(dynamicQuery);

        var content = await context.Client.GetAsync($"api/lucene/content?indexName={index}&query={query}", TestContext.Current.CancellationToken);
        var queryResults = await content.Content.ReadAsAsync<LuceneQueryResults>();

        // Test
        Assert.Equal(2, queryResults.Items.Count());
        var contentItems = queryResults.Items.Select(x => JObject.FromObject(x).Deserialize<ContentItem>());

        Assert.True(contentItems.All(x => x.DisplayText.Contains("Orchard", StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public async Task BoostingBody_Default_HaveTitlesNotContainingOrchardAppearFirst()
    {
        using var context = new LuceneContext();
        await context.InitializeAsync();

        // Act
        var index = "ArticleIndex";
        // { "from": 0, "size": 2, "query": { "simple_query_string": { "analyze_wildcard": true, "fields": ["Content.ContentItem.DisplayText_Normalized", "Content.BodyAspect.Body^2"], "query": "orchard*" } } }
        var dynamicQuery = new
        {
            from = 0,
            size = 2,
            query = new
            {
                simple_query_string = new
                {
                    analyze_wildcard = true,
                    fields = new string[] { "Content.ContentItem.DisplayText_Normalized", "Content.BodyAspect.Body^2" },
                    query = "orchard*",
                },
            },
        };

        var query = JConvert.SerializeObject(dynamicQuery);
        var content = await context.Client.GetAsync($"api/lucene/content?indexName={index}&query={query}", TestContext.Current.CancellationToken);
        var queryResults = await content.Content.ReadAsAsync<LuceneQueryResults>();

        // Test
        Assert.Equal(2, queryResults.Items.Count());
        var contentItems = queryResults.Items.Select(x => JObject.FromObject(x).Deserialize<ContentItem>());

        Assert.False(contentItems.All(x => x.DisplayText.Contains("Orchard", StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public async Task SimpleQueryWildcardHasResults_Default_Succeeds()
    {
        using var context = new LuceneContext();
        await context.InitializeAsync();

        // Act
        // Should find articles with "Orchard" in the title.

        var index = "ArticleIndex";

        // { "from": 0, "size": 1, "query": { "simple_query_string": { "analyze_wildcard": true, "fields": ["Content.ContentItem.DisplayText.Normalized"], "query": "orch*" } } }
        object dynamicQuery = new
        {
            from = 0,
            size = 1,
            query = new
            {
                simple_query_string = new
                {
                    analyze_wildcard = true,
                    fields = new string[] { "Content.ContentItem.DisplayText.Normalized" },
                    query = "orch*",
                },
            },
        };

        var query = JConvert.SerializeObject(dynamicQuery);

        var content = await context.Client.GetAsync($"api/lucene/content?indexName={index}&query={query}", TestContext.Current.CancellationToken);
        var queryResults = await content.Content.ReadAsAsync<LuceneQueryResults>();

        // Test
        Assert.NotEmpty(queryResults.Items);
        var contentItems = queryResults.Items.Select(x => JObject.FromObject(x).Deserialize<ContentItem>());

        Assert.Contains("Orchard", contentItems.First().DisplayText, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task TwoWildcardQueriesWithBoostHasResults_Default_Succeeds()
    {
        using (var context = new LuceneContext())
        {
            await context.InitializeAsync();

            // Act
            // Should find articles with "Orchard" in the title
            var index = "ArticleIndex";

            var query = """
                {
                    "from": 0,
                    "size": 10,
                    "query": {
                        "bool": {
                            "should": [
                                {
                                    "wildcard": {
                                        "Content.ContentItem.DisplayText.Normalized": {
                                            "value": "orch*",
                                            "boost": 2
                                        }
                                    }
                                },
                                {
                                    "wildcard": {
                                        "Content.BodyAspect.Body": {
                                            "value": "orchar*",
                                            "boost": 5
                                        }
                                    }
                                }
                            ]
                        }
                    }
                }
            """;
            var content = await context.Client.GetAsync($"api/lucene/content?indexName={index}&query={query}", TestContext.Current.CancellationToken);
            var queryResults = await content.Content.ReadAsAsync<LuceneQueryResults>();
            var contentItems = queryResults.Items.Select(x => JObject.FromObject(x).Deserialize<ContentItem>());

            // Test
            Assert.NotEmpty(contentItems);
            Assert.True(contentItems.Count() >= 4);

            Assert.Contains("Orchard", contentItems.ElementAt(0).GetOrCreate<HtmlBodyPart>().Html, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Orchard", contentItems.ElementAt(1).GetOrCreate<HtmlBodyPart>().Html, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Orchard", contentItems.ElementAt(2).DisplayText, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Orchard", contentItems.ElementAt(3).DisplayText, StringComparison.OrdinalIgnoreCase);
        }
        ;
    }

    [Fact]
    public async Task LuceneQueryTemplateWithSpecialCharacters_Default_DoesNotThrowError()
    {
        using var context = new LuceneContext();
        await context.InitializeAsync();

        // Act
        var index = "ArticleIndex";
        var queryTemplate = "\r\r\n{% assign testVariable = \"48yvsghn194eft8axztaves25h\" %}\n\n{\n  \"query\": {\n    \"bool\": {\n      \"must\": [\n        { \"term\" : { \"Content.ContentItem.ContentType\" : \"Article\" } },\n        { \"term\": { \"Content.ContentItem.Published\" : \"true\" } },\n      ]\n    }\n  }\n}";

        var content = await context.Client.GetAsync($"api/lucene/content?indexName={index}&query={queryTemplate}", TestContext.Current.CancellationToken);
        var queryResults = await content.Content.ReadAsAsync<LuceneQueryResults>();

        // Assert
        Assert.NotNull(queryResults);
        Assert.NotEmpty(queryResults.Items);

        var contentItems = queryResults.Items.Select(x => JObject.FromObject(x).Deserialize<ContentItem>());

        Assert.Contains("Orchard", contentItems.First().DisplayText, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Content_WithoutQueryIndexPermission_IsForbidden()
    {
        using var context = new LuceneContext()
            .WithPermissionsContext(CreatePermissionsContext(CommonPermissions.ViewContent));
        await context.InitializeAsync();

        var response = await context.Client.GetAsync($"api/lucene/content?indexName=ArticleIndex&query={s_allArticlesQuery}", TestContext.Current.CancellationToken);

        Assert.Contains(response.StatusCode, new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden });
    }

    [Fact]
    public async Task Documents_WithoutQueryIndexPermission_IsForbidden()
    {
        using var context = new LuceneContext()
            .WithPermissionsContext(CreatePermissionsContext(CommonPermissions.ViewContent));
        await context.InitializeAsync();

        var response = await context.Client.GetAsync($"api/lucene/documents?indexName=ArticleIndex&query={s_allArticlesQuery}", TestContext.Current.CancellationToken);

        Assert.Contains(response.StatusCode, new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden });
    }

    [Fact]
    public async Task Content_UnknownIndex_ReturnsNotFound()
    {
        using var context = new LuceneContext()
            .WithPermissionsContext(CreatePermissionsContext(IndexingPermissions.QuerySearchIndex, CommonPermissions.ViewContent));
        await context.InitializeAsync();

        var response = await context.Client.GetAsync($"api/lucene/content?indexName=UnknownIndex&query={s_allArticlesQuery}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Content_WithViewContentPermission_ReturnsContentItems()
    {
        using var context = new LuceneContext()
            .WithPermissionsContext(CreatePermissionsContext(IndexingPermissions.QuerySearchIndex, CommonPermissions.ViewContent));
        await context.InitializeAsync();

        var response = await context.Client.GetAsync($"api/lucene/content?indexName=ArticleIndex&query={s_allArticlesQuery}", TestContext.Current.CancellationToken);
        var queryResults = await response.Content.ReadAsAsync<LuceneQueryResults>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotEmpty(queryResults.Items);
    }

    [Fact]
    public async Task Content_WithoutViewContentPermission_FiltersContentItems()
    {
        using var context = new LuceneContext()
            .WithPermissionsContext(CreatePermissionsContext(IndexingPermissions.QuerySearchIndex));
        await context.InitializeAsync();

        var response = await context.Client.GetAsync($"api/lucene/content?indexName=ArticleIndex&query={s_allArticlesQuery}", TestContext.Current.CancellationToken);
        var queryResults = await response.Content.ReadAsAsync<LuceneQueryResults>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(queryResults.Items);
    }

    [Fact]
    public async Task Documents_WithQueryIndexPermission_ReturnsDocuments()
    {
        using var context = new LuceneContext()
            .WithPermissionsContext(CreatePermissionsContext(IndexingPermissions.QuerySearchIndex));
        await context.InitializeAsync();

        var response = await context.Client.GetAsync($"api/lucene/documents?indexName=ArticleIndex&query={s_allArticlesQuery}", TestContext.Current.CancellationToken);
        var queryResults = await response.Content.ReadAsAsync<LuceneQueryResults>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotEmpty(queryResults.Items);
    }

    private static PermissionsContext CreatePermissionsContext(params Permission[] permissions)
    {
        return new PermissionsContext
        {
            UsePermissionsContext = true,
            AuthorizedPermissions = [LuceneSearchPermissions.QueryLuceneApi, .. permissions],
        };
    }
}
