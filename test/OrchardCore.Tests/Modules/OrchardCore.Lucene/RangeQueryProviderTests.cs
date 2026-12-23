using System.Text.Json.Nodes;
using Lucene.Net.Search;
using OrchardCore.Lucene.QueryProviders;
using OrchardCore.Lucene.QueryProviders.Filters;

namespace OrchardCore.Tests.Modules.OrchardCore.Lucene;

public class RangeQueryProviderTests
{
    [Fact]
    public void CreateQuery_NumericRangeWithOnlyLowerBound_ReturnsQuery()
    {
        var query = JsonNode.Parse("""{"price":{"gte":10}}""")!.AsObject();

        var result = new RangeQueryProvider().CreateQuery(null, null, "range", query);

        Assert.NotNull(result);
    }

    [Fact]
    public void CreateQuery_NumericRangeWithOnlyUpperBound_ReturnsQuery()
    {
        var query = JsonNode.Parse("""{"price":{"lte":10}}""")!.AsObject();

        var result = new RangeQueryProvider().CreateQuery(null, null, "range", query);

        Assert.NotNull(result);
    }

    [Fact]
    public void CreateFilteredQuery_NumericRangeWithOnlyLowerBound_ReturnsQuery()
    {
        var filter = JsonNode.Parse("""{"price":{"gte":10}}""")!;

        var result = new RangeFilterProvider().CreateFilteredQuery(null, null, "range", filter, new BooleanQuery());

        Assert.NotNull(result);
    }

    [Fact]
    public void CreateFilteredQuery_UnsupportedBound_IdentifiesValueKind()
    {
        var filter = JsonNode.Parse("""{"price":{"gte":true}}""")!;

        var exception = Assert.Throws<ArgumentException>(() =>
            new RangeFilterProvider().CreateFilteredQuery(null, null, "range", filter, new BooleanQuery()));

        Assert.Equal("Unsupported range value type: True", exception.Message);
    }

    [Fact]
    public void CreateQuery_QueryStringWithoutQuery_ThrowsArgumentException()
    {
        var query = JsonNode.Parse("""{"default_field":"Title"}""")!.AsObject();

        var exception = Assert.Throws<ArgumentException>(() =>
            new QueryStringQueryProvider().CreateQuery(null, null, "query_string", query));

        Assert.Contains("requires a [query] property", exception.Message);
    }
}
