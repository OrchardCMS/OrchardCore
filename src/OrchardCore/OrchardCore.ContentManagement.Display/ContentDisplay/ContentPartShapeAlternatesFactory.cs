using OrchardCore.DisplayManagement;

namespace OrchardCore.ContentManagement.Display.ContentDisplay;

/// <summary>
/// Provides the alternates of the shapes that contain the fields of a content part.
/// </summary>
internal static class ContentPartShapeAlternatesFactory
{
    private static readonly AlternateCache<(string ContentType, string PartType, string PartName, string Stereotype, string DisplayType)> s_display = new(BuildDisplayAlternates);
    private static readonly AlternateCache<(string ContentType, string PartType, string PartName, bool IsNamedPart)> s_editor = new(BuildEditorAlternates);

    /// <summary>
    /// Gets the alternates of a <c>ContentPart</c> shape.
    /// </summary>
    public static AlternateSet GetDisplayAlternates(string contentType, string partType, string partName, string stereotype, string displayType)
        => s_display.Get((contentType, partType, partName, stereotype, displayType));

    /// <summary>
    /// Gets the alternates of a <c>ContentPart_Edit</c> shape.
    /// </summary>
    public static AlternateSet GetEditorAlternates(string contentType, string partType, string partName, bool isNamedPart)
        => s_editor.Get((contentType, partType, partName, isNamedPart));

    private static AlternateSet BuildDisplayAlternates((string ContentType, string PartType, string PartName, string Stereotype, string DisplayType) key)
    {
        var (contentType, partType, partName, stereotype, displayType) = key;
        var alternates = new List<string>();
        var suffixes = new[] { string.Empty, "_" + displayType };

        foreach (var suffix in suffixes)
        {
            // eg. ServicePart,  ServicePart.Summary
            alternates.Add($"{partType}{suffix}");

            // [ContentType]_[DisplayType]__[PartType]
            // e.g. LandingPage-ServicePart, LandingPage-ServicePart.Summary
            alternates.Add($"{contentType}{suffix}__{partType}");

            if (stereotype is not null)
            {
                // [Stereotype]_[DisplayType]__[PartType],
                // e.g. Widget-ServicePart
                alternates.Add($"{stereotype}{suffix}__{partType}");
            }
        }

        if (partType != partName)
        {
            foreach (var suffix in suffixes)
            {
                // [ContentType]_[DisplayType]__[PartName]
                // e.g. Employee-Address1, Employee-Address2
                alternates.Add($"{contentType}{suffix}__{partName}");

                if (stereotype is not null)
                {
                    // [Stereotype]_[DisplayType]__[PartType]__[PartName]
                    // e.g. Widget-Services
                    alternates.Add($"{stereotype}{suffix}__{partType}__{partName}");
                }
            }
        }

        return [.. alternates];
    }

    private static AlternateSet BuildEditorAlternates((string ContentType, string PartType, string PartName, bool IsNamedPart) key)
    {
        const string shapeType = "ContentPart_Edit";

        var (contentType, partType, partName, isNamedPart) = key;

        // ContentPart_Edit__[PartType]
        // eg ContentPart-ServicePart.Edit
        var partAlternate = $"{shapeType}__{partType}";

        // ContentPart_Edit__[ContentType]__[PartType]
        // e.g. ContentPart-LandingPage-ServicePart.Edit
        var contentTypeAlternate = $"{shapeType}__{contentType}__{partType}";

        // ContentPart_Edit__[ContentType]__[PartName]
        // e.g. ContentPart-LandingPage-BillingService.Edit ContentPart-LandingPage-HelplineService.Edit
        return isNamedPart
            ? [partAlternate, contentTypeAlternate, $"{shapeType}__{contentType}__{partName}"]
            : [partAlternate, contentTypeAlternate];
    }
}
