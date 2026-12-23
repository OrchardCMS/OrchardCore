using OrchardCore.ContentManagement.Display.ViewModels;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Descriptors.ShapePlacementStrategy;

namespace OrchardCore.ContentManagement.Display.Placement;

/// <summary>
/// Matches the shapes of the content items that have one of the content parts.
/// </summary>
public class ContentPartPlacementNodeFilterProvider : ContentPlacementParseFilterProviderBase, IPlacementNodeFilterProvider
{
    public string Key => "contentPart";

    public Func<ShapePlacementContext, bool> CreateFilter(object expression)
    {
        var contentParts = PlacementFilterExpression.GetValues(expression);

        return context => GetContent(context) is { } contentItem && Array.Exists(contentParts, contentItem.Has);
    }
}

/// <summary>
/// Matches the shapes of the content items that have one of the content types or stereotypes. A name that ends with
/// <c>*</c> is a prefix.
/// </summary>
public class ContentTypePlacementNodeFilterProvider : ContentPlacementParseFilterProviderBase, IPlacementNodeFilterProvider
{
    public string Key => "contentType";

    public Func<ShapePlacementContext, bool> CreateFilter(object expression)
    {
        var values = PlacementFilterExpression.GetValues(expression);
        var names = values.Where(value => !value.EndsWith('*')).ToArray();
        var prefixes = values.Where(value => value.EndsWith('*')).Select(value => value[..^1]).ToArray();

        return context => GetContent(context) is { } contentItem &&
            (IsMatch(contentItem.ContentType) || IsMatch((context.ZoneShape.Model as ContentItemViewModel)?.Stereotype));

        bool IsMatch(string name)
            => Array.IndexOf(names, name) >= 0 ||
                Array.Exists(prefixes, prefix => (name ?? string.Empty).StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    }
}

public class ContentPlacementParseFilterProviderBase
{
    protected static bool HasContent(ShapePlacementContext context)
        => GetContent(context) is not null;

    protected static ContentItem GetContent(ShapePlacementContext context)
        => context.ZoneShape?.GetContentItem();
}
