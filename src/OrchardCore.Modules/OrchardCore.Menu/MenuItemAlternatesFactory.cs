using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Utilities;

namespace OrchardCore.Menu;

internal static class MenuItemAlternatesFactory
{
    private static readonly AlternateCache<(string ContentType, string Differentiator, int Level)> s_menuItem = new(static key => BuildAlternates("MenuItem__", key));
    private static readonly AlternateCache<(string ContentType, string Differentiator, int Level)> s_menuItemLink = new(static key => BuildAlternates("MenuItemLink__", key));

    public static AlternateSet GetMenuItemAlternates(string contentType, string differentiator, int level)
        => s_menuItem.Get((contentType ?? string.Empty, differentiator ?? string.Empty, level));

    public static AlternateSet GetMenuItemLinkAlternates(string contentType, string differentiator, int level)
        => s_menuItemLink.Get((contentType ?? string.Empty, differentiator ?? string.Empty, level));

    private static AlternateSet BuildAlternates(string prefix, (string ContentType, string Differentiator, int Level) key)
    {
        var contentType = key.ContentType.EncodeAlternateElement();
        var level = "__level__" + key.Level;

        AlternateSet alternates =
        [
            // MenuItem__level__[level] e.g. MenuItem-level-2
            prefix + "level__" + key.Level,
            // MenuItem__[ContentType] e.g. MenuItem-HtmlMenuItem
            // MenuItem__[ContentType]__level__[level] e.g. MenuItem-HtmlMenuItem-level-2
            prefix + contentType,
            prefix + contentType + level,
        ];

        if (key.Differentiator.Length == 0)
        {
            return alternates;
        }

        return alternates.AddRange(
        [
            // MenuItem__[MenuName] e.g. MenuItem-MainMenu
            // MenuItem__[MenuName]__level__[level] e.g. MenuItem-MainMenu-level-2
            prefix + key.Differentiator,
            prefix + key.Differentiator + level,
            // MenuItem__[MenuName]__[ContentType] e.g. MenuItem-MainMenu-HtmlMenuItem
            // MenuItem__[MenuName]__[ContentType]__level__[level] e.g. MenuItem-MainMenu-HtmlMenuItem-level-2
            prefix + key.Differentiator + "__" + contentType,
            prefix + key.Differentiator + "__" + contentType + level,
        ]);
    }
}
