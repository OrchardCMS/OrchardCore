using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Utilities;

namespace OrchardCore.Taxonomies;

internal static class TermAlternatesFactory
{
    private static readonly AlternateCache<(string ContentType, string DisplayType)> s_termPart = new(static key =>
    [
        $"TermPart_{key.DisplayType}",
        $"{key.ContentType}__TermPart",
        $"{key.ContentType}_{key.DisplayType}__TermPart",
    ]);

    private static readonly AlternateCache<(string Differentiator, string ContentType)> s_term = new(static key =>
        key.Differentiator.Length == 0
            ? ["Term__" + key.ContentType.EncodeAlternateElement()]
            :
            [
                "Term__" + key.Differentiator,
                "Term__" + key.ContentType.EncodeAlternateElement(),
            ]);

    public static AlternateSet GetTermPartAlternates(string contentType, string displayType)
        => s_termPart.Get((contentType ?? string.Empty, displayType ?? string.Empty));

    public static AlternateSet GetTermAlternates(string differentiator, string termContentType)
        => s_term.Get((differentiator ?? string.Empty, termContentType ?? string.Empty));
}
