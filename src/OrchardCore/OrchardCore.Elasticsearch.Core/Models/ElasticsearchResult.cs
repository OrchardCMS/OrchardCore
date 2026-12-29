using System.Text.Json.Nodes;
using Elastic.Clients.Elasticsearch;

namespace OrchardCore.Elasticsearch;

public class ElasticsearchResult
{
    public IList<ElasticsearchRecord> TopDocs { get; set; }

    public IList<ElasticsearchRecord> Fields { get; set; }

    public long Count { get; set; }

    public long TotalCount { get; set; }

    public SearchResponse<JsonObject> SearchResponse { get; set; }
}

public class ElasticsearchRecord
{
    /// <summary>
    /// Gets or sets the Elasticsearch document identifier (<c>_id</c>).
    /// </summary>
    public string Id { get; set; }

    public JsonObject Value { get; }

    public IReadOnlyDictionary<string, IReadOnlyCollection<string>> Highlights { get; set; }

    public double? Score { get; set; }

    public ElasticsearchRecord(JsonObject value)
    {
        ArgumentNullException.ThrowIfNull(value);

        Value = value;
    }
}
