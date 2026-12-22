using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Utilities;

namespace OrchardCore.Alias.Services;

/// <summary>
/// Provides cached alternate patterns for Content shapes with Alias.
/// Alternates are computed once per unique alias and display type combination and cached for reuse.
/// </summary>
internal static class AliasAlternatesFactory
{
    private static readonly AlternateCache<(string Alias, string DisplayType)> s_alternates = new(static key =>
    {
        var encodedAlias = key.Alias.EncodeAlternateElement();

        return
        [
            // Content__Alias__[Alias] e.g. Content-Alias-example, Content-Alias-my-page
            $"Content__Alias__{encodedAlias}",

            // Content_[DisplayType]__Alias__[Alias] e.g. Content-Alias-example.Summary, Content-Alias-my-page.Summary
            $"Content_{key.DisplayType}__Alias__{encodedAlias}",
        ];
    });

    public static AlternateSet GetAlternates(string alias, string displayType)
        => s_alternates.Get((alias, displayType));
}
