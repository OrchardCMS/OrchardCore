using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Utilities;

namespace OrchardCore.Alias.Services;

/// <summary>
/// Provides cached alternate patterns for Widget shapes with Alias.
/// Alternates are computed once per unique alias and display type combination and cached for reuse.
/// </summary>
internal static class WidgetAliasAlternatesFactory
{
    private static readonly AlternateCache<(string Alias, string DisplayType)> s_alternates = new(static key =>
    {
        var encodedAlias = key.Alias.EncodeAlternateElement();

        return
        [
            // Widget__Alias__[Alias] e.g. Widget-Alias-example, Widget-Alias-my-page
            $"Widget__Alias__{encodedAlias}",

            // Widget_[DisplayType]__Alias__[Alias] e.g. Widget-Alias-example.Summary, Widget-Alias-my-page.Summary
            $"Widget_{key.DisplayType}__Alias__{encodedAlias}",
        ];
    });

    public static AlternateSet GetAlternates(string alias, string displayType)
        => s_alternates.Get((alias, displayType));
}
