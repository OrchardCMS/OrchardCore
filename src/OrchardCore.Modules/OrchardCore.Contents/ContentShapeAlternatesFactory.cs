using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Utilities;

namespace OrchardCore.Contents;

internal static class ContentShapeAlternatesFactory
{
    private static readonly AlternateCache<(string ContentType, string DisplayType)> s_content = new(static key =>
    {
        var contentType = key.ContentType.EncodeAlternateElement();

        return
        [
            // Content_[DisplayType] e.g. Content.Summary
            "Content_" + key.DisplayType.EncodeAlternateElement(),
            // Content__[ContentType] e.g. Content-BlogPost
            "Content__" + contentType,
            // Content_[DisplayType]__[ContentType] e.g. Content-BlogPost.Summary
            "Content_" + key.DisplayType + "__" + contentType,
        ];
    });

    public static AlternateSet GetAlternates(string contentType, string displayType)
        => s_content.Get((contentType, displayType ?? string.Empty));
}
