using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Utilities;

namespace OrchardCore.Autoroute.Services;

/// <summary>
/// Provides cached alternate patterns for Widget shapes with Autoroute.
/// Alternates are computed once per unique slug and display type combination and cached for reuse.
/// </summary>
internal static class WidgetAutorouteAlternatesFactory
{
    private static readonly AlternateCache<(string Path, string DisplayType)> s_alternates = new(static key =>
    {
        var encodedSlug = key.Path.EncodeAlternateElement().Replace("/", "__");

        return
        [
            // Widget__Slug__[Slug] e.g. Widget-Slug-example, Widget-Slug-blog-my-post
            $"Widget__Slug__{encodedSlug}",

            // Widget_[DisplayType]__Slug__[Slug] e.g. Widget-Slug-example.Summary, Widget-Slug-blog-my-post.Summary
            $"Widget_{key.DisplayType}__Slug__{encodedSlug}",
        ];
    });

    public static AlternateSet GetAlternates(string path, string displayType)
        => s_alternates.Get((path, displayType));
}
