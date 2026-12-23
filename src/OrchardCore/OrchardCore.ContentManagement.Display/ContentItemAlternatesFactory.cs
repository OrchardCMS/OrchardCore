using OrchardCore.DisplayManagement;

namespace OrchardCore.ContentManagement.Display;

/// <summary>
/// Provides the alternates of the shapes of the content items.
/// </summary>
internal static class ContentItemAlternatesFactory
{
    private static readonly AlternateCache<(string Stereotype, string DisplayType, string ShapeType, string ContentType)> s_display = new(BuildDisplayAlternates);
    private static readonly AlternateCache<(string Stereotype, string ShapeType, string ContentType)> s_editor = new(BuildEditorAlternates);

    /// <summary>
    /// Gets the alternates of a content item shape.
    /// </summary>
    /// <param name="stereotype">The stereotype of the content type, or <see langword="null"/>.</param>
    /// <param name="displayType">The display type.</param>
    /// <param name="shapeType">The type of the shape.</param>
    /// <param name="contentType">The content type.</param>
    public static AlternateSet GetDisplayAlternates(string stereotype, string displayType, string shapeType, string contentType)
        => s_display.Get((stereotype, displayType, shapeType, contentType));

    /// <summary>
    /// Gets the alternates of a content item editor shape.
    /// </summary>
    /// <param name="stereotype">The stereotype of the content type, or <see langword="null"/>.</param>
    /// <param name="shapeType">The type of the shape.</param>
    /// <param name="contentType">The content type.</param>
    public static AlternateSet GetEditorAlternates(string stereotype, string shapeType, string contentType)
        => s_editor.Get((stereotype, shapeType, contentType));

    private static AlternateSet BuildDisplayAlternates((string Stereotype, string DisplayType, string ShapeType, string ContentType) key)
    {
        var (stereotype, displayType, shapeType, contentType) = key;

        // [Stereotype]_[DisplayType]__[ContentType] e.g. Content-BlogPost.Summary
        var contentTypeAlternate = $"{shapeType}__{contentType}";

        if (stereotype is null)
        {
            return [contentTypeAlternate];
        }

        // Stereotype_[DisplayType] is the fallback, e.g. Stereotype.Summary
        // [Stereotype]_[DisplayType] e.g. Menu.Summary
        return displayType == OrchardCoreConstants.DisplayType.Detail
            ? ["Stereotype", stereotype, contentTypeAlternate]
            : [$"Stereotype_{displayType}", $"{stereotype}_{displayType}", contentTypeAlternate];
    }

    private static AlternateSet BuildEditorAlternates((string Stereotype, string ShapeType, string ContentType) key)
    {
        var (stereotype, shapeType, contentType) = key;

        // [Stereotype]_Edit__[ContentType] e.g. Content-Menu.Edit
        var contentTypeAlternate = $"{shapeType}__{contentType}";

        // Stereotype_Edit is the fallback, e.g. Stereotype.Edit
        // [Stereotype]_Edit e.g. Menu.Edit
        return stereotype is null
            ? [contentTypeAlternate]
            : ["Stereotype_Edit", shapeType, contentTypeAlternate];
    }
}
