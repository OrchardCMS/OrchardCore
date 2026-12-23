using System.Collections.Concurrent;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using Microsoft.AspNetCore.Html;

namespace OrchardCore.DisplayManagement;

/// <summary>
/// The named arguments of a shape created in a template, by the <c>shape</c> tag helper or a Liquid tag. The shape
/// type isn't associated to a model type there, so the model is created from the arguments when the shape is rendered.
/// </summary>
public sealed class ShapeArguments : Dictionary<string, object>
{
    private static readonly ConcurrentDictionary<Type, Dictionary<string, PropertyInfo>> s_properties = new();

    public ShapeArguments()
        : base(StringComparer.OrdinalIgnoreCase)
    {
    }

    /// <summary>
    /// Creates a model and sets its properties from the arguments with the same names, converting their values.
    /// </summary>
    internal TModel CreateModel<TModel>()
    {
        var model = Activator.CreateInstance<TModel>();

        foreach (var (name, value) in this)
        {
            if (value is not null)
            {
                TrySetProperty(model, name, value);
            }
        }

        return model;
    }

    /// <summary>
    /// Sets a property of a model by name, converting its value.
    /// </summary>
    /// <returns>Whether the model has the property.</returns>
    internal static bool TrySetProperty(object model, string name, object value)
    {
        var properties = s_properties.GetOrAdd(model.GetType(), static type => type
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.SetMethod is { IsPublic: true } && property.GetIndexParameters().Length == 0)
            // A property can hide the one of a base type.
            .DistinctBy(property => property.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(property => property.Name, StringComparer.OrdinalIgnoreCase));

        if (!properties.TryGetValue(name, out var property))
        {
            return false;
        }

        // Setting null to a property that can't hold it sets its default value.
        property.SetValue(model, value is null ? null : ConvertTo(value, property.PropertyType));

        return true;
    }

    private static object ConvertTo(object value, Type type)
    {
        if (type.IsInstanceOfType(value))
        {
            return value;
        }

        type = Nullable.GetUnderlyingType(type) ?? type;

        if (type == typeof(string))
        {
            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        if (type == typeof(IHtmlContent))
        {
            return new HtmlContentBuilder().Append(Convert.ToString(value, CultureInfo.InvariantCulture));
        }

        if (value is string text)
        {
            // An empty attribute doesn't set a number or a date.
            return string.IsNullOrWhiteSpace(text) ? null : TypeDescriptor.GetConverter(type).ConvertFromInvariantString(text);
        }

        return value is IConvertible ? Convert.ChangeType(value, type, CultureInfo.InvariantCulture) : value;
    }
}
