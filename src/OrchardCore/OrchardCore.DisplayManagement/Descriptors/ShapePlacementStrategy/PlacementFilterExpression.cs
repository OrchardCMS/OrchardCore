using System.Text.Json.Nodes;

namespace OrchardCore.DisplayManagement.Descriptors.ShapePlacementStrategy;

/// <summary>
/// Reads the expressions of the filters of a placement rule.
/// </summary>
public static class PlacementFilterExpression
{
    /// <summary>
    /// Gets the values of an expression that is either a single string or an array of strings.
    /// </summary>
    public static string[] GetValues(object expression)
        => expression switch
        {
            null => [],
            string value => [value],
            IEnumerable<string> values => values.Where(value => value is not null).ToArray(),
            _ => JNode.FromObject(expression) switch
            {
                JsonArray array => array.Values<string>().Where(value => value is not null).ToArray(),
                { } node when node.Value<string>() is { } value => [value],
                _ => [],
            },
        };
}
