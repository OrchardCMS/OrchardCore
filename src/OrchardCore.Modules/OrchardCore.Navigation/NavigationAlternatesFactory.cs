using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Utilities;

namespace OrchardCore.Navigation;

internal static class NavigationAlternatesFactory
{
    private static readonly AlternateCache<string> s_navigation = new(static menuName => ["Navigation__" + menuName.EncodeAlternateElement()]);

    private static readonly AlternateCache<(string MenuName, int Level)> s_navigationItem = new(static key =>
    {
        var menuName = key.MenuName.EncodeAlternateElement();

        return
        [
            "NavigationItem__level__" + key.Level,
            "NavigationItem__" + menuName,
            "NavigationItem__" + menuName + "__level__" + key.Level,
        ];
    });

    private static readonly AlternateCache<(string MenuName, int Level, string Id)> s_navigationItemLink = new(static key =>
    {
        var menuName = key.MenuName.EncodeAlternateElement();

        AlternateSet alternates =
        [
            "NavigationItemLink__level__" + key.Level,
            "NavigationItemLink__" + menuName,
            "NavigationItemLink__" + menuName + "__level__" + key.Level,
        ];

        return key.Id.Length == 0 ? alternates : alternates.Add("NavigationItemLink_Id__" + key.Id);
    });

    private static readonly AlternateCache<string> s_navigationItemText = new(static id => ["NavigationItemText_Id__" + id]);

    public static AlternateSet GetNavigationAlternates(string menuName)
        => s_navigation.Get(menuName ?? string.Empty);

    public static AlternateSet GetNavigationItemAlternates(string menuName, int level)
        => s_navigationItem.Get((menuName ?? string.Empty, level));

    public static AlternateSet GetNavigationItemLinkAlternates(string menuName, int level, string id)
        => s_navigationItemLink.Get((menuName ?? string.Empty, level, id ?? string.Empty));

    public static AlternateSet GetNavigationItemTextAlternates(string id)
        => s_navigationItemText.Get(id);
}
