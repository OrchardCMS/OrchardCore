using System.Globalization;
using System.IO.Hashing;
using System.Runtime.InteropServices;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using OrchardCore.DisplayManagement;

namespace OrchardCore.Navigation;

public static class NavigationHelper
{
    /// <summary>
    /// Adds the shapes of the menu items to the shape of a menu, and selects the ones of the current page.
    /// </summary>
    /// <param name="menu">The <c>Navigation</c> shape.</param>
    /// <param name="menuItems">The menu items of the first level.</param>
    /// <param name="viewContext">The current <see cref="ViewContext"/>.</param>
    public static void PopulateMenu(Shape menu, IEnumerable<MenuItem> menuItems, ViewContext viewContext)
    {
        PopulateMenuLevel(menu, menu.GetModel<NavigationViewModel>(), parent: null, menuItems, viewContext);
        ApplySelection(menu);
    }

    private static void PopulateMenuLevel(Shape parentShape, NavigationViewModel menu, NavigationItemViewModel parent, IEnumerable<MenuItem> menuItems, ViewContext viewContext)
    {
        foreach (var menuItem in menuItems)
        {
            var model = new NavigationItemViewModel
            {
                Text = menuItem.Text,
                Href = menuItem.Href,
                Target = menuItem.Target,
                Url = menuItem.Url,
                LinkToFirstChild = menuItem.LinkToFirstChild,
                RouteValues = menuItem.RouteValues,
                Item = menuItem,
                Menu = menu,
                Parent = parent,
                Level = (parent?.Level ?? 0) + 1,
                Priority = menuItem.Priority,
                Local = menuItem.LocalNav,
                Hash = ComputeStableHash(parent?.Hash, menuItem.Text.Value),
            };

            MarkAsSelectedIfMatchesPath(menuItem, model, viewContext);

            var shape = new Shape("NavigationItem", model) { Id = menuItem.Id };

            foreach (var className in menuItem.Classes)
            {
                shape.Classes.Add(className);
            }

            if (menuItem.Items is { Count: > 0 })
            {
                PopulateMenuLevel(shape, menu, model, menuItem.Items, viewContext);
            }

            parentShape.Add(shape, menuItem.Position);
        }
    }

    internal static void MarkAsSelectedIfMatchesPath(MenuItem menuItem, NavigationItemViewModel item, ViewContext viewContext)
    {
        if (string.IsNullOrEmpty(menuItem.Href) || menuItem.Href[0] != '/')
        {
            item.Selected = false;
            return;
        }

        // Strip query string and fragment from the menu item href to get a pure path for comparison.
        var hrefSpan = menuItem.Href.AsSpan();
        var queryIndex = hrefSpan.IndexOf('?');
        var fragmentIndex = hrefSpan.IndexOf('#');

        // Use the earliest terminator (query string or fragment) to isolate the path.
        var pathEndIndex = queryIndex >= 0 && fragmentIndex >= 0
            ? Math.Min(queryIndex, fragmentIndex)
            : queryIndex >= 0 ? queryIndex
            : fragmentIndex >= 0 ? fragmentIndex
            : -1;

        var hrefPath = RemovePathBase(
            (pathEndIndex >= 0 ? hrefSpan[..pathEndIndex] : hrefSpan).ToString(),
            viewContext.HttpContext.Request.PathBase);

        var requestPath = RemovePathBase(
            viewContext.HttpContext.Request.Path.Value ?? "/",
            viewContext.HttpContext.Request.PathBase);

        var hrefSegmentCount = CountPathSegments(hrefPath);
        var requestSegmentCount = CountPathSegments(requestPath);
        var matchingSegmentCount = CountLeadingMatchingPathSegments(requestPath, hrefPath);

        // Must match at least more than one leading segment to be considered a match, so that
        // the root menu item ("/admin") does not always match.
        if (matchingSegmentCount > 1)
        {
            // Score by matching leading segments so routes with more shared context
            // (like a specific content item id) outrank broader ancestors.
            item.Score += matchingSegmentCount * 2;

            // Slightly favor complete href prefix matches over partial overlap.
            if (matchingSegmentCount == hrefSegmentCount)
            {
                item.Score += 1;

                // Exact path match gets a small additional boost.
                if (hrefSegmentCount == requestSegmentCount)
                {
                    item.Score += 1;
                }
            }
        }

        item.Selected = item.Score > 0;
    }

    internal static string RemovePathBase(string path, PathString pathBase)
    {
        if (!pathBase.HasValue)
        {
            return path;
        }

        var pathBaseValue = pathBase.Value.TrimEnd('/');

        if (path.Equals(pathBaseValue, StringComparison.OrdinalIgnoreCase))
        {
            return "/";
        }

        if (path.StartsWith(pathBaseValue + "/", StringComparison.OrdinalIgnoreCase))
        {
            return path[pathBaseValue.Length..];
        }

        return path;
    }

    internal static int CountPathSegments(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return 0;
        }

        var span = path.AsSpan();
        var count = 0;
        var inSegment = false;

        for (int i = 0; i < span.Length; i++)
        {
            if (span[i] == '/')
            {
                if (inSegment)
                {
                    count++;
                    inSegment = false;
                }
            }
            else
            {
                inSegment = true;
            }
        }

        if (inSegment)
        {
            count++;
        }

        return count;
    }

    internal static int CountLeadingMatchingPathSegments(string requestPath, string hrefPath)
    {
        if (string.IsNullOrEmpty(requestPath) || string.IsNullOrEmpty(hrefPath))
        {
            return 0;
        }

        var requestSpan = requestPath.AsSpan().Trim('/');
        var hrefSpan = hrefPath.AsSpan().Trim('/');

        var matchingSegments = 0;
        var requestPos = 0;
        var hrefPos = 0;

        while (true)
        {
            SkipSlashes(requestSpan, ref requestPos);
            SkipSlashes(hrefSpan, ref hrefPos);

            if (requestPos >= requestSpan.Length || hrefPos >= hrefSpan.Length)
            {
                break;
            }

            var requestStart = requestPos;
            while (requestPos < requestSpan.Length && requestSpan[requestPos] != '/')
            {
                requestPos++;
            }

            var hrefStart = hrefPos;
            while (hrefPos < hrefSpan.Length && hrefSpan[hrefPos] != '/')
            {
                hrefPos++;
            }

            var requestSegment = requestSpan[requestStart..requestPos];
            var hrefSegment = hrefSpan[hrefStart..hrefPos];

            if (!requestSegment.Equals(hrefSegment, StringComparison.OrdinalIgnoreCase))
            {
                break;
            }

            matchingSegments++;
        }

        return matchingSegments;
    }

    private static void SkipSlashes(ReadOnlySpan<char> path, ref int pos)
    {
        while (pos < path.Length && path[pos] == '/')
        {
            pos++;
        }
    }

    /// <summary>
    /// Ensures only one menuitem (and its ancestors) are marked as selected for the menu.
    /// </summary>
    /// <param name="parentShape">The menu shape.</param>
    internal static void ApplySelection(Shape parentShape)
    {
        var ancestor = GetHighestPrioritySelectedMenuItem(parentShape)?.Parent;

        while (ancestor is not null)
        {
            ancestor.Selected = true;
            ancestor = ancestor.Parent;
        }
    }

    /// <summary>
    /// Traverses the menu and returns the selected item with the highest priority.
    /// </summary>
    /// <param name="parentShape">The menu shape.</param>
    /// <returns>The model of the selected menu item.</returns>
    private static NavigationItemViewModel GetHighestPrioritySelectedMenuItem(Shape parentShape)
    {
        NavigationItemViewModel result = null;

        var tempStack = new Stack<Shape>([parentShape]);

        while (tempStack.Count > 0)
        {
            // evaluate first
            var shape = tempStack.Pop();

            if (shape.Model is NavigationItemViewModel { Selected: true } item)
            {
                if (result == null) // found the first one
                {
                    result = item;
                }
                else // found more selected: tie break required.
                {
                    if (item.Score > result.Score)
                    {
                        result.Selected = false;
                        result = item;
                    }
                    else if (item.Priority > result.Priority)
                    {
                        result.Selected = false;
                        result = item;
                    }
                    else
                    {
                        item.Selected = false;
                    }
                }
            }

            // add children to the stack to be evaluated too
            foreach (var child in shape.Items)
            {
                tempStack.Push(child);
            }
        }

        return result;
    }

    /// <summary>
    /// Computes a deterministic hash identifying a menu item across requests. Unlike
    /// <see cref="string.GetHashCode()"/>, which is randomized per process, the result is stable
    /// across restarts and load-balanced instances.
    /// </summary>
    internal static string ComputeStableHash(string parentHash, string value)
    {
        if (string.IsNullOrEmpty(parentHash))
        {
            return XxHash32.HashToUInt32(MemoryMarshal.AsBytes(value.AsSpan())).ToString(CultureInfo.InvariantCulture);
        }

        var hash = new XxHash32();

        hash.Append(MemoryMarshal.AsBytes(parentHash.AsSpan()));
        hash.Append(stackalloc byte[] { 0 }); // separator
        hash.Append(MemoryMarshal.AsBytes(value.AsSpan()));

        return hash.GetCurrentHashAsUInt32().ToString(CultureInfo.InvariantCulture);
    }
}
