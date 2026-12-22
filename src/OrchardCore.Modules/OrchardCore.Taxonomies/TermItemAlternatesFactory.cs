using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Utilities;

namespace OrchardCore.Taxonomies;

internal static class TermItemAlternatesFactory
{
    private static readonly AlternateCache<(string ContentType, string Differentiator, int Level)> s_termItem = new(static key => BuildAlternates("TermItem__", key));
    private static readonly AlternateCache<(string ContentType, string Differentiator, int Level)> s_termContentItem = new(static key => BuildAlternates("TermContentItem__", key));

    public static AlternateSet GetTermItemAlternates(string contentType, string differentiator, int level)
        => s_termItem.Get((contentType ?? string.Empty, differentiator ?? string.Empty, level));

    public static AlternateSet GetTermContentItemAlternates(string contentType, string differentiator, int level)
        => s_termContentItem.Get((contentType ?? string.Empty, differentiator ?? string.Empty, level));

    private static AlternateSet BuildAlternates(string prefix, (string ContentType, string Differentiator, int Level) key)
    {
        var contentType = key.ContentType.EncodeAlternateElement();
        var level = "__level__" + key.Level;

        AlternateSet alternates =
        [
            // TermItem__level__[level] e.g. TermItem-level-2
            prefix + "level__" + key.Level,
            // TermItem__[ContentType] e.g. TermItem-Category
            // TermItem__[ContentType]__level__[level] e.g. TermItem-Category-level-2
            prefix + contentType,
            prefix + contentType + level,
        ];

        if (key.Differentiator.Length == 0)
        {
            return alternates;
        }

        return alternates.AddRange(
        [
            // TermItem__[Differentiator] e.g. TermItem-Categories, TermItem-Travel
            // TermItem__[Differentiator]__level__[level] e.g. TermItem-Categories-level-2
            prefix + key.Differentiator,
            prefix + key.Differentiator + level,
            // TermItem__[Differentiator]__[ContentType] e.g. TermItem-Categories-Category
            // TermItem__[Differentiator]__[ContentType]__level__[level] e.g. TermItem-Categories-Category-level-2
            prefix + key.Differentiator + "__" + contentType,
            prefix + key.Differentiator + "__" + contentType + level,
        ]);
    }
}
