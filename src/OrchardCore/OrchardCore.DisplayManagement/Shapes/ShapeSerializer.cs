using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace OrchardCore.DisplayManagement.Shapes;

/// <summary>
/// Describes a shape in JSON, to inspect it in the console of a browser.
/// </summary>
/// <remarks>
/// Only the type of the model is given, as a model can hold anything, for instance a user with its credentials.
/// </remarks>
public static class ShapeSerializer
{
    private static readonly JsonSerializerOptions s_serializerOptions = new()
    {
        ReferenceHandler = ReferenceHandler.IgnoreCycles,
    };

    /// <summary>
    /// Returns the description of a shape, its items and its zones.
    /// </summary>
    public static JsonObject ShapeToJson(this Shape shape)
        // A shape can be added to itself, or to one of its items.
        => Serialize(shape, []);

    private static JsonObject Serialize(Shape shape, HashSet<Shape> parents)
    {
        if (shape is null || !parents.Add(shape))
        {
            return [];
        }

        var json = new JsonObject
        {
            // Provides a convenient identifier in console.
            ["Shape"] = shape.Name ?? shape.Type ?? "Content",
        };

        Add(nameof(shape.Type), shape.Type);
        Add(nameof(shape.DisplayType), shape.DisplayType);
        Add(nameof(shape.Differentiator), shape.Differentiator);
        Add(nameof(shape.Prefix), shape.Prefix);
        Add(nameof(shape.Position), shape.Position);
        Add(nameof(shape.PlacementSource), shape.PlacementSource);
        Add(nameof(shape.Tab), shape.Tab.Name);
        Add(nameof(shape.Card), shape.Card.Name);
        Add(nameof(shape.Column), shape.Column.Name);
        Add(nameof(shape.Model), shape.Model?.GetType().FullName);
        AddList(nameof(shape.Alternates), shape.Alternates);
        AddList(nameof(shape.Wrappers), shape.Wrappers);

        if (shape.Arguments is { Count: > 0 } arguments)
        {
            json[nameof(shape.Arguments)] = JObject.FromObject(arguments.ToDictionary(), s_serializerOptions);
        }

        AddShapes(nameof(shape.Zones), shape.Zones);
        AddShapes(nameof(shape.Items), shape.Items);

        parents.Remove(shape);

        return json;

        void Add(string name, string value)
        {
            if (!string.IsNullOrEmpty(value))
            {
                json[name] = value;
            }
        }

        void AddList(string name, AlternateSet values)
        {
            if (values.Count > 0)
            {
                json[name] = new JsonArray([.. values.Select(value => JsonValue.Create(value))]);
            }
        }

        void AddShapes(string name, IReadOnlyList<Shape> shapes)
        {
            if (shapes.Count > 0)
            {
                json[name] = new JsonArray([.. shapes.Select(item => Serialize(item, parents))]);
            }
        }
    }
}
