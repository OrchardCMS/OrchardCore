using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Utilities;

namespace OrchardCore.Autoroute.Services;

/// <summary>
/// Provides cached alternate patterns for Content shapes with Autoroute.
/// Alternates are computed once per unique slug and display type combination and cached for reuse.
/// </summary>
internal static class AutorouteAlternatesFactory
{
    private static readonly AlternateCache<(string Path, string DisplayType)> s_alternates = new(static key =>
    {
        var encodedSlug = key.Path.EncodeAlternateElement().Replace("/", "__");

        return
        [
            // Content__Slug__[Slug] e.g. Content-Slug-example, Content-Slug-blog-my-post
            $"Content__Slug__{encodedSlug}",

            // Content_[DisplayType]__Slug__[Slug] e.g. Content-Slug-example.Summary, Content-Slug-blog-my-post.Summary
            $"Content_{key.DisplayType}__Slug__{encodedSlug}",
        ];
    });

    public static AlternateSet GetAlternates(string path, string displayType)
        => s_alternates.Get((path, displayType));
}
