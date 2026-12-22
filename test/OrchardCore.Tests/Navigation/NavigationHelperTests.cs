using Microsoft.AspNetCore.Mvc.Rendering;
using OrchardCore.DisplayManagement;
using OrchardCore.Navigation;

namespace OrchardCore.Tests.Navigation;

public class NavigationHelperTests
{
    #region Test factories

    private static ViewContext CreateViewContext(string requestPath, string pathBase = "")
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Path = requestPath;
        httpContext.Request.PathBase = pathBase;
        return new ViewContext { HttpContext = httpContext };
    }

    private static MenuItem CreateMenuItem(string href, string text = "Item") =>
        new()
        {
            Href = href,
            Text = new LocalizedString(text, text),
        };

    private static Shape CreateMenuShape() => new("Navigation", new NavigationViewModel());

    private static Shape CreateItemShape(bool selected, int score = 0, int priority = 0) =>
        new("NavigationItem", new NavigationItemViewModel { Selected = selected, Score = score, Priority = priority });

    private static void AddItem(Shape parent, Shape item, string position)
    {
        item.GetModel<NavigationItemViewModel>().Parent = parent.Model as NavigationItemViewModel;
        parent.Add(item, position);
    }

    private static bool IsSelected(Shape item) => item.GetModel<NavigationItemViewModel>().Selected;

    private static void InvokeMarkAsSelectedIfMatchesPath(
        MenuItem menuItem, NavigationItemViewModel shape, ViewContext viewContext) =>
        NavigationHelper.MarkAsSelectedIfMatchesPath(menuItem, shape, viewContext);

    private static void InvokeApplySelection(Shape parentShape) =>
        NavigationHelper.ApplySelection(parentShape);

    #endregion

    // -----------------------------------------------------------------------
    // CountPathSegments
    // -----------------------------------------------------------------------

    [Theory]
    [InlineData(null, 0)]
    [InlineData("", 0)]
    [InlineData("/", 0)]
    [InlineData("/Admin", 1)]
    [InlineData("/Admin/", 1)]
    [InlineData("/Admin/Contents", 2)]
    [InlineData("/Admin/Contents/", 2)]
    [InlineData("/a/b/c", 3)]
    public void CountPathSegments_ReturnsCorrectCount(string path, int expected)
    {
        var result = NavigationHelper.CountPathSegments(path);
        Assert.Equal(expected, result);
    }

    // -----------------------------------------------------------------------
    // CountLeadingMatchingPathSegments  (also covers CollapseSlashes indirectly)
    // -----------------------------------------------------------------------

    [Theory]
    [InlineData("/Admin", "/Admin", 1)]
    [InlineData("/Admin/Contents", "/Admin/Contents", 2)]
    [InlineData("/Admin/Contents/123", "/Admin/Contents", 2)]   // request longer — prefix match
    [InlineData("/Admin", "/Admin/Contents", 1)]                // request shorter — partial match only
    [InlineData("/Other", "/Admin", 0)]                         // no match
    [InlineData("", "/Admin", 0)]                               // empty request
    [InlineData("/Admin", "", 0)]                               // empty href
    [InlineData("/ADMIN/CONTENTS", "/admin/contents", 2)]       // case-insensitive
    public void CountLeadingMatchingPathSegments_ReturnsCorrectCount(
        string requestPath, string hrefPath, int expected)
    {
        var result = NavigationHelper.CountLeadingMatchingPathSegments(requestPath, hrefPath);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void CountLeadingMatchingPathSegments_WithDoubleSlashInRequest_MatchesNormalized()
    {
        // Fix #5 — embedded double-slashes must be collapsed before comparison.
        var result = NavigationHelper.CountLeadingMatchingPathSegments("/Admin//Contents", "/Admin/Contents");

        Assert.Equal(2, result);
    }

    [Fact]
    public void CountLeadingMatchingPathSegments_WithDoubleSlashInHref_MatchesNormalized()
    {
        var result = NavigationHelper.CountLeadingMatchingPathSegments("/Admin/Contents", "/Admin//Contents");

        Assert.Equal(2, result);
    }

    [Fact]
    public void CountLeadingMatchingPathSegments_MismatchAfterMatchingSegments_ReturnsMatchCount()
    {
        var result = NavigationHelper.CountLeadingMatchingPathSegments("/Admin/Other", "/Admin/Contents");

        Assert.Equal(1, result);
    }

    // -----------------------------------------------------------------------
    // RemovePathBase
    // -----------------------------------------------------------------------

    [Theory]
    [InlineData("/Admin/Contents", "", "/Admin/Contents")]
    [InlineData("/Admin/Contents", "/", "/Admin/Contents")]
    [InlineData("/myapp/Admin/Contents", "/myapp", "/Admin/Contents")]
    [InlineData("/myapp", "/myapp", "/")]
    [InlineData("/myapp/", "/myapp", "/")]
    [InlineData("/other/path", "/myapp", "/other/path")]
    [InlineData("/myapp/Admin", "/myapp/", "/Admin")]          // trailing slash in pathBase
    public void RemovePathBase_ReturnsCorrectPath(string path, string pathBase, string expected)
    {
        var result = NavigationHelper.RemovePathBase(path, new PathString(pathBase));

        Assert.Equal(expected, result);
    }

    // -----------------------------------------------------------------------
    // ComputeStableHash
    // -----------------------------------------------------------------------

    [Fact]
    public void ComputeStableHash_NullParentHash_ReturnsNonEmptyString()
    {
        var result = NavigationHelper.ComputeStableHash(null, "Content");
        Assert.NotEmpty(result);
    }

    [Fact]
    public void ComputeStableHash_EmptyParentHash_ReturnsNonEmptyString()
    {
        var result = NavigationHelper.ComputeStableHash("", "Content");
        Assert.NotEmpty(result);
    }

    [Fact]
    public void ComputeStableHash_SameInputs_ReturnIdenticalHash()
    {
        var h1 = NavigationHelper.ComputeStableHash(null, "Content");
        var h2 = NavigationHelper.ComputeStableHash(null, "Content");
        Assert.Equal(h1, h2);
    }

    [Fact]
    public void ComputeStableHash_DifferentValues_ReturnDifferentHashes()
    {
        var h1 = NavigationHelper.ComputeStableHash(null, "Content");
        var h2 = NavigationHelper.ComputeStableHash(null, "Other");
        Assert.NotEqual(h1, h2);
    }

    [Fact]
    public void ComputeStableHash_WithAndWithoutParentHash_ReturnDifferentHashes()
    {
        var withParent = NavigationHelper.ComputeStableHash("parent", "Content");
        var withoutParent = NavigationHelper.ComputeStableHash(null, "Content");
        Assert.NotEqual(withParent, withoutParent);
    }

    [Fact]
    public void ComputeStableHash_DifferentParentHashes_ReturnDifferentHashes()
    {
        var h1 = NavigationHelper.ComputeStableHash("parent1", "Content");
        var h2 = NavigationHelper.ComputeStableHash("parent2", "Content");
        Assert.NotEqual(h1, h2);
    }

    // -----------------------------------------------------------------------
    // MarkAsSelectedIfMatchesPath
    // -----------------------------------------------------------------------

    [Fact]
    public void MarkAsSelectedIfMatchesPath_ExactMatch_SetsSelectedAndPositiveScore()
    {
        var item = CreateMenuItem("/Admin/Contents");
        var shape = new NavigationItemViewModel();

        InvokeMarkAsSelectedIfMatchesPath(item, shape, CreateViewContext("/Admin/Contents"));

        Assert.True(shape.Selected);
        Assert.True(shape.Score > 0);
    }

    [Fact]
    public void MarkAsSelectedIfMatchesPath_SingleSegmentPrefixHref_DoesNotSetSelectedForDeeperRequest()
    {
        var item = CreateMenuItem("/Admin");
        var shape = new NavigationItemViewModel();

        InvokeMarkAsSelectedIfMatchesPath(item, shape, CreateViewContext("/Admin/Contents"));

        Assert.False(shape.Selected);
        Assert.Equal(0, shape.Score);
    }

    [Fact]
    public void MarkAsSelectedIfMatchesPath_NoPathMatch_DoesNotSetSelected()
    {
        var item = CreateMenuItem("/Other");
        var shape = new NavigationItemViewModel();

        InvokeMarkAsSelectedIfMatchesPath(item, shape, CreateViewContext("/Admin/Contents"));

        Assert.False(shape.Selected);
    }

    [Fact]
    public void MarkAsSelectedIfMatchesPath_RelativeHref_DoesNotSetSelected()
    {
        var item = CreateMenuItem("relative/path");
        var shape = new NavigationItemViewModel();

        InvokeMarkAsSelectedIfMatchesPath(item, shape, CreateViewContext("/relative/path"));

        Assert.False(shape.Selected);
    }

    [Fact]
    public void MarkAsSelectedIfMatchesPath_EmptyHref_DoesNotSetSelected()
    {
        var item = CreateMenuItem("");
        var shape = new NavigationItemViewModel();

        InvokeMarkAsSelectedIfMatchesPath(item, shape, CreateViewContext("/Admin"));

        Assert.False(shape.Selected);
    }

    [Fact]
    public void MarkAsSelectedIfMatchesPath_HrefWithQueryString_StripsQueryAndMatches()
    {
        var item = CreateMenuItem("/Admin/Contents?page=1&filter=active");
        var shape = new NavigationItemViewModel();

        InvokeMarkAsSelectedIfMatchesPath(item, shape, CreateViewContext("/Admin/Contents"));

        Assert.True(shape.Selected);
    }

    [Fact]
    public void MarkAsSelectedIfMatchesPath_HrefWithFragment_StripsFragmentAndMatches()
    {
        // Fix #2 — fragment must be stripped before path comparison.
        var item = CreateMenuItem("/Admin/Contents#section");
        var shape = new NavigationItemViewModel();

        InvokeMarkAsSelectedIfMatchesPath(item, shape, CreateViewContext("/Admin/Contents"));

        Assert.True(shape.Selected);
    }

    [Fact]
    public void MarkAsSelectedIfMatchesPath_HrefWithQueryAndFragment_StripsAllAndMatches()
    {
        var item = CreateMenuItem("/Admin/Contents?page=1#section");
        var shape = new NavigationItemViewModel();

        InvokeMarkAsSelectedIfMatchesPath(item, shape, CreateViewContext("/Admin/Contents"));

        Assert.True(shape.Selected);
    }

    [Fact]
    public void MarkAsSelectedIfMatchesPath_FragmentBeforeQueryString_StripsCorrectly()
    {
        // Unusual but valid: href with fragment appearing before a literal '?' in the fragment text.
        // The code should pick the earliest of '#' and '?'.
        var item = CreateMenuItem("/Admin/Contents#frag?param=1");
        var shape = new NavigationItemViewModel();

        InvokeMarkAsSelectedIfMatchesPath(item, shape, CreateViewContext("/Admin/Contents"));

        Assert.True(shape.Selected);
    }

    [Fact]
    public void MarkAsSelectedIfMatchesPath_WithPathBase_StripsPathBaseAndMatches()
    {
        var item = CreateMenuItem("/Admin/Contents");
        var shape = new NavigationItemViewModel();

        InvokeMarkAsSelectedIfMatchesPath(item, shape, CreateViewContext("/myapp/Admin/Contents", "/myapp"));

        Assert.True(shape.Selected);
    }

    [Fact]
    public void MarkAsSelectedIfMatchesPath_CaseInsensitiveMatch()
    {
        var item = CreateMenuItem("/Admin/Contents");
        var shape = new NavigationItemViewModel();

        InvokeMarkAsSelectedIfMatchesPath(item, shape, CreateViewContext("/admin/contents"));

        Assert.True(shape.Selected);
    }

    [Fact]
    public void MarkAsSelectedIfMatchesPath_ExactMatchScoresHigherThanPrefixMatch()
    {
        var exactItem = CreateMenuItem("/Admin/Contents");
        var prefixItem = CreateMenuItem("/Admin");
        var exactShape = new NavigationItemViewModel();
        var prefixShape = new NavigationItemViewModel();
        var viewContext = CreateViewContext("/Admin/Contents");

        InvokeMarkAsSelectedIfMatchesPath(exactItem, exactShape, viewContext);
        InvokeMarkAsSelectedIfMatchesPath(prefixItem, prefixShape, viewContext);

        Assert.True(exactShape.Score > prefixShape.Score);
    }

    [Fact]
    public void MarkAsSelectedIfMatchesPath_LongerMatchingPrefixScoresHigher()
    {
        // /Admin/Contents should score higher than /Admin when request is /Admin/Contents/123
        var deeper = CreateMenuItem("/Admin/Contents");
        var shallower = CreateMenuItem("/Admin");
        var deeperShape = new NavigationItemViewModel();
        var shallowerShape = new NavigationItemViewModel();
        var viewContext = CreateViewContext("/Admin/Contents/123");

        InvokeMarkAsSelectedIfMatchesPath(deeper, deeperShape, viewContext);
        InvokeMarkAsSelectedIfMatchesPath(shallower, shallowerShape, viewContext);

        Assert.True(deeperShape.Score > shallowerShape.Score);
    }

    [Fact]
    public void MarkAsSelectedIfMatchesPath_SingleSegmentHref_RequestLongerThanHref_DoesNotMatch()
    {
        // /Admin should not match /Admin/Contents because only one leading segment matches.
        var item = CreateMenuItem("/Admin");
        var shape = new NavigationItemViewModel();

        InvokeMarkAsSelectedIfMatchesPath(item, shape, CreateViewContext("/Admin/Contents"));

        Assert.False(shape.Selected);
        Assert.Equal(0, shape.Score);
    }

    // -----------------------------------------------------------------------
    // ApplySelection / GetHighestPrioritySelectedMenuItem
    // -----------------------------------------------------------------------

    [Fact]
    public void ApplySelection_SingleSelectedItem_RemainsSelected()
    {
        var root = CreateMenuShape();
        var child = CreateItemShape(selected: true, score: 2);
        AddItem(root, child, "");

        InvokeApplySelection(root);

        Assert.True(IsSelected(child));
    }

    [Fact]
    public void ApplySelection_TwoSelectedItems_HigherScoreWins()
    {
        var root = CreateMenuShape();
        var low = CreateItemShape(selected: true, score: 1);
        var high = CreateItemShape(selected: true, score: 3);
        AddItem(root, low, "1");
        AddItem(root, high, "2");

        InvokeApplySelection(root);

        Assert.False(IsSelected(low));
        Assert.True(IsSelected(high));
    }

    [Fact]
    public void ApplySelection_EqualScore_HigherPriorityWins()
    {
        var root = CreateMenuShape();
        var lowPriority = CreateItemShape(selected: true, score: 2, priority: 0);
        var highPriority = CreateItemShape(selected: true, score: 2, priority: 10);
        AddItem(root, lowPriority, "1");
        AddItem(root, highPriority, "2");

        InvokeApplySelection(root);

        Assert.False(IsSelected(lowPriority));
        Assert.True(IsSelected(highPriority));
    }

    [Fact]
    public void ApplySelection_SelectedLeaf_PropagatesSelectionToParent()
    {
        var root = CreateMenuShape();
        var parent = CreateItemShape(selected: false);
        var child = CreateItemShape(selected: true, score: 2);
        AddItem(root, parent, "1");
        AddItem(parent, child, "1");

        InvokeApplySelection(root);

        Assert.True(IsSelected(child));
        Assert.True(IsSelected(parent));
    }

    [Fact]
    public void ApplySelection_NoSelectedItems_NothingChanges()
    {
        var root = CreateMenuShape();
        var child1 = CreateItemShape(selected: false);
        var child2 = CreateItemShape(selected: false);
        AddItem(root, child1, "1");
        AddItem(root, child2, "2");

        InvokeApplySelection(root);

        Assert.False(IsSelected(child1));
        Assert.False(IsSelected(child2));
    }

    [Fact]
    public void ApplySelection_DeepTree_OnlyHighestScoredLeafAndAncestorsSelected()
    {
        var root = CreateMenuShape();

        var branch1 = CreateItemShape(selected: false);
        var leaf1 = CreateItemShape(selected: true, score: 2);    // /Admin match
        AddItem(root, branch1, "1");
        AddItem(branch1, leaf1, "1");

        var branch2 = CreateItemShape(selected: false);
        var leaf2 = CreateItemShape(selected: true, score: 5);   // /Admin/Contents match — wins
        AddItem(root, branch2, "2");
        AddItem(branch2, leaf2, "1");

        InvokeApplySelection(root);

        Assert.False(IsSelected(leaf1));
        Assert.False(IsSelected(branch1));
        Assert.True(IsSelected(leaf2));
        Assert.True(IsSelected(branch2));
    }

    // -----------------------------------------------------------------------
    // PopulateMenu — end-to-end integration
    // -----------------------------------------------------------------------

    [Fact]
    public void PopulateMenu_SingleItem_CreatesMenuItemShape()
    {
        var menu = CreateMenuShape();
        var viewContext = CreateViewContext("/Admin");

        var items = new[]
        {
            CreateMenuItem("/Admin", "Dashboard"),
        };

        NavigationHelper.PopulateMenu(menu, items, viewContext);

        var item = Assert.Single(menu.Items);
        Assert.Equal("NavigationItem", item.Type);
        Assert.Equal("Dashboard", item.GetModel<NavigationItemViewModel>().Text.Value);
    }

    [Fact]
    public void PopulateMenu_ExactUrlMatch_MarksItemSelected()
    {
        var menu = CreateMenuShape();
        var viewContext = CreateViewContext("/Admin/Contents");

        var items = new[]
        {
            CreateMenuItem("/Other", "Other"),
            CreateMenuItem("/Admin/Contents", "Contents"),
        };

        NavigationHelper.PopulateMenu(menu, items, viewContext);

        var shapes = menu.Items;
        Assert.False(IsSelected(shapes[0]));
        Assert.True(IsSelected(shapes[1]));
    }

    [Fact]
    public void PopulateMenu_MultipleMatchingItems_OnlyHighestScoredIsSelected()
    {
        var menu = CreateMenuShape();
        var viewContext = CreateViewContext("/Admin/Contents");

        // Both match the request path, but /Admin/Contents is a more specific match.
        var items = new[]
        {
            CreateMenuItem("/Admin", "Admin"),
            CreateMenuItem("/Admin/Contents", "Contents"),
        };

        NavigationHelper.PopulateMenu(menu, items, viewContext);

        var shapes = menu.Items;
        var adminShape = shapes.Single(s => s.GetModel<NavigationItemViewModel>().Text.Value == "Admin");
        var contentsShape = shapes.Single(s => s.GetModel<NavigationItemViewModel>().Text.Value == "Contents");

        Assert.True(IsSelected(contentsShape));
        Assert.False(IsSelected(adminShape));
    }

    [Fact]
    public void PopulateMenu_NestedItems_BuildsHierarchy()
    {
        var menu = CreateMenuShape();
        var viewContext = CreateViewContext("/Admin");

        var child = CreateMenuItem("/Admin/Sub", "Sub");
        var root = new MenuItem
        {
            Href = "/Admin",
            Text = new LocalizedString("Admin", "Admin"),
            Items = [child],
        };

        NavigationHelper.PopulateMenu(menu, [root], viewContext);

        var rootShape = Assert.Single(menu.Items);
        var childShape = Assert.Single(rootShape.Items);
        Assert.Equal("Sub", childShape.GetModel<NavigationItemViewModel>().Text.Value);
        Assert.Same(rootShape.Model, childShape.GetModel<NavigationItemViewModel>().Parent);
    }

    [Fact]
    public void PopulateMenu_SelectedChildItem_PropagatesSelectionToParent()
    {
        var menu = CreateMenuShape();
        var viewContext = CreateViewContext("/Admin/Contents");

        var child = CreateMenuItem("/Admin/Contents", "Contents");
        var rootItem = new MenuItem
        {
            Href = "/Admin",
            Text = new LocalizedString("Admin", "Admin"),
            Items = [child],
        };

        NavigationHelper.PopulateMenu(menu, [rootItem], viewContext);

        var rootShape = Assert.Single(menu.Items);
        var childShape = Assert.Single(rootShape.Items);

        Assert.True(IsSelected(childShape));
        Assert.True(IsSelected(rootShape));
    }
}
