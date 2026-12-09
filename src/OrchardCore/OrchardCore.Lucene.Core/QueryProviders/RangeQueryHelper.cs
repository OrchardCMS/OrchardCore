using System.Text.Json;
using System.Text.Json.Nodes;
using Lucene.Net.Search;

namespace OrchardCore.Lucene.QueryProviders;

internal static class RangeQueryHelper
{
    public static Query CreateNumericRangeQuery(
        string field,
        JsonNode gt,
        JsonNode lt,
        bool includeLower,
        bool includeUpper,
        JsonValueKind nodeKind)
    {
        long? minInt = null;
        long? maxInt = null;
        var isIntRange = true;

        if (gt is not null)
        {
            isIntRange = gt.AsValue().TryGetValue<long>(out var value);
            if (isIntRange)
            {
                minInt = value;
            }
        }

        if (isIntRange && lt is not null)
        {
            isIntRange = lt.AsValue().TryGetValue<long>(out var value);
            if (isIntRange)
            {
                maxInt = value;
            }
        }

        if (isIntRange)
        {
            return NumericRangeQuery.NewInt64Range(field, minInt, maxInt, includeLower, includeUpper);
        }

        double? minFloat = null;
        double? maxFloat = null;
        var isDoubleRange = true;

        if (gt is not null)
        {
            isDoubleRange = gt.AsValue().TryGetValue<double>(out var value);
            if (isDoubleRange)
            {
                minFloat = value;
            }
        }

        if (isDoubleRange && lt is not null)
        {
            isDoubleRange = lt.AsValue().TryGetValue<double>(out var value);
            if (isDoubleRange)
            {
                maxFloat = value;
            }
        }

        if (!isDoubleRange)
        {
            throw new ArgumentException($"Unsupported range value type: {nodeKind}");
        }

        return NumericRangeQuery.NewDoubleRange(field, minFloat, maxFloat, includeLower, includeUpper);
    }
}
