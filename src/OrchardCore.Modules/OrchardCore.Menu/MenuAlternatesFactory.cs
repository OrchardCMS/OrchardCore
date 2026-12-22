using OrchardCore.DisplayManagement;

namespace OrchardCore.Menu;

internal static class MenuAlternatesFactory
{
    private static readonly AlternateCache<string> s_menu = new(static differentiator => ["Menu__" + differentiator]);

    public static AlternateSet GetMenuAlternates(string differentiator)
        => s_menu.Get(differentiator);
}
