using System.Net;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using Fluid;
using OrchardCore.ContentManagement;
using OrchardCore.Liquid;
using OrchardCore.Lists.Models;

namespace OrchardCore.Tests.Modules.OrchardCore.Lists;

public class SeveralListsTests
{
    [Theory]
    [InlineData("Article", "Magazine", "Articles")]
    [InlineData("Page", "Magazine", "News")]
    [InlineData("Page", null, "News")]
    [InlineData("BlogPost", "Magazine", null)]
    [InlineData("RawHtml", "Magazine", null)]
    public async Task CreateAsync_WithoutListPartName_AssignsTheListPartAcceptingTheContentType(string contentType, string containerContentType, string expected)
    {
        using var context = new SeveralListsContext();
        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var contentManager = scope.ServiceProvider.GetRequiredService<IContentManager>();
            var contentItem = await SeveralListsContext.CreateItemAsync(contentManager, "Item", contentType, null, containerContentType: containerContentType);

            // No name stands for the list part named 'ListPart'.
            Assert.True(contentItem.TryGet<ContainedPart>(out var containedPart));
            Assert.Equal(expected, containedPart.ListPartName);
        });
    }

    [Fact]
    public async Task ListFilters_ListPartName_ReturnTheItemsOfTheListPart()
    {
        using var context = new SeveralListsContext();
        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var liquidTemplateManager = scope.ServiceProvider.GetRequiredService<ILiquidTemplateManager>();

            var result = await liquidTemplateManager.RenderStringAsync(
                """
                {{ "magazine" | list_count }} {{ "magazine" | list_count: "ListPart" }} {{ "magazine" | list_count: "Articles" }} {{ "magazine" | list_count: "News" }}
                {{ "magazine" | list_items: "Articles" | map: "DisplayText" | join: "," }}
                """,
                NullEncoder.Default);

            Assert.Equal(["5 3 2 0", "Article 1,Article 2"], result.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
        });
    }

    [Fact]
    public async Task GraphQL_SeveralListParts_ReturnsTheItemsOfEachListPart()
    {
        using var context = new SeveralListsContext();
        await context.InitializeAsync();

        var result = await context.GraphQLClient.Content.Query(
            """
            magazine {
                list { contentItems { displayText } }
                articles { contentItems(first: 1) { displayText } }
                news { contentItems { displayText } }
            }
            blogPost(where: { displayText: "Article 1" }) {
                displayText
                magazine { listPartName }
            }
            """);

        var magazine = result["data"]["magazine"][0];

        Assert.Equal(["Default 1", "Default 2", "Unassigned"], GetDisplayTexts(magazine["list"]["contentItems"]));
        Assert.Equal(["Article 1"], GetDisplayTexts(magazine["articles"]["contentItems"]));
        Assert.Empty(GetDisplayTexts(magazine["news"]["contentItems"]));

        Assert.Equal("Articles", result["data"]["blogPost"][0]["magazine"]["listPartName"].ToString());
    }

    [Fact]
    public async Task Feed_SeveralListParts_ReturnsTheItemsOfTheListPart()
    {
        using var context = new SeveralListsContext();
        await context.InitializeAsync();

        Assert.Equal(["Magazine", "Default 1", "Default 2", "Unassigned"], await GetFeedTitlesAsync(string.Empty));
        Assert.Equal(["Magazine - Articles", "Article 1", "Article 2"], await GetFeedTitlesAsync("?partName=Articles"));

        // An unknown list doesn't have a feed.
        Assert.Equal(HttpStatusCode.NotFound, await GetFeedStatusAsync("?partName=Unknown"));

        // Each list has its own options.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var contentManager = scope.ServiceProvider.GetRequiredService<IContentManager>();
            var magazine = await contentManager.GetAsync(SeveralListsContext.ListId, VersionOptions.DraftRequired);
            magazine.Content.Articles.DisableRssFeed = true;
            magazine.Content.ListPart.FeedItemsCount = 0;
            await contentManager.PublishAsync(magazine);
        });

        Assert.Equal(HttpStatusCode.NotFound, await GetFeedStatusAsync("?partName=Articles"));
        Assert.Equal(["Magazine"], await GetFeedTitlesAsync(string.Empty));
        Assert.Equal(["Magazine - News"], await GetFeedTitlesAsync("?partName=News"));

        async Task<string[]> GetFeedTitlesAsync(string query)
        {
            var feed = XDocument.Parse(await context.Client.GetStringAsync($"Contents/Lists/{SeveralListsContext.ListId}/rss{query}", TestContext.Current.CancellationToken));
            var channel = feed.Root.Element("channel");

            return [channel.Element("title").Value, .. channel.Elements("item").Select(item => item.Element("title").Value).Order()];
        }

        async Task<HttpStatusCode> GetFeedStatusAsync(string query)
        {
            using var response = await context.Client.GetAsync($"Contents/Lists/{SeveralListsContext.ListId}/rss{query}", TestContext.Current.CancellationToken);

            return response.StatusCode;
        }
    }

    private static string[] GetDisplayTexts(JsonNode contentItems)
        => contentItems.AsArray().Select(contentItem => contentItem["displayText"].ToString()).ToArray();
}
