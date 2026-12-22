using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Utilities;

namespace OrchardCore.Navigation;

internal static class BreadcrumbAlternatesFactory
{
    private static readonly AlternateCache<(string Name, string DisplayType)> s_breadcrumb = new(static key =>
    {
        var name = key.Name.EncodeAlternateElement();

        // The most specific alternate is the last one, which is the one the display engine looks for first.
        if (key.DisplayType.Length == 0)
        {
            return ["Breadcrumb__" + name];
        }

        var displayType = key.DisplayType.EncodeAlternateElement();

        return
        [
            "Breadcrumb__" + name,
            "Breadcrumb_" + displayType,
            "Breadcrumb_" + displayType + "__" + name,
        ];
    });

    private static readonly AlternateCache<(string Name, string Id, string DisplayType)> s_breadcrumbItem = new(static key =>
    {
        var name = key.Name.EncodeAlternateElement();
        var id = key.Id.EncodeAlternateElement();
        var displayType = key.DisplayType.EncodeAlternateElement();

        var alternates = new List<string>(7)
        {
            "BreadcrumbItem__" + name,
        };

        if (id.Length > 0)
        {
            alternates.Add("BreadcrumbItem__" + id);
            alternates.Add("BreadcrumbItem__" + name + "__" + id);
        }

        if (displayType.Length > 0)
        {
            alternates.Add("BreadcrumbItem_" + displayType);
            alternates.Add("BreadcrumbItem_" + displayType + "__" + name);

            if (id.Length > 0)
            {
                alternates.Add("BreadcrumbItem_" + displayType + "__" + id);
                alternates.Add("BreadcrumbItem_" + displayType + "__" + name + "__" + id);
            }
        }

        return [.. alternates];
    });

    public static AlternateSet GetBreadcrumbAlternates(string name, string displayType)
        => s_breadcrumb.Get((name ?? string.Empty, displayType ?? string.Empty));

    public static AlternateSet GetBreadcrumbItemAlternates(string name, string id, string displayType)
        => s_breadcrumbItem.Get((name ?? string.Empty, id ?? string.Empty, displayType ?? string.Empty));
}
