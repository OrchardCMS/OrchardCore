using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Html;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.ViewModels;
using OrchardCore.DisplayManagement.Zones;
using OrchardCore.Tests.Stubs;

namespace OrchardCore.Tests.DisplayManagement.Zones;

public sealed class ZoneShapesTests : IDisposable
{
    private readonly TestShapeRenderer _renderer = new();

    public ZoneShapesTests()
    {
        _renderer
            .AddTemplate("Zone", ZoneShapes.Zone)
            .AddTemplate("ContentZone", ZoneShapes.ContentZone)
            .AddTemplate("CardGrouping", ZoneShapes.CardGrouping)
            .AddTemplate("ColumnGrouping", ZoneShapes.ColumnGrouping)
            .AddTemplate("TabContainer", context => RenderElementAsync(context, "class=\"tab-container\"", context.RenderItemsAsync))
            .AddTemplate("Tab", context => RenderElementAsync(context, "class=\"tab\"", context.RenderItemsAsync))
            .AddTemplate("CardContainer", context => RenderElementAsync(context, "class=\"card-container\"", context.RenderItemsAsync))
            // Like the Card shape of the application, it renders the columns of its shapes.
            .AddTemplate("Card", context => RenderElementAsync(
                context,
                $"class=\"card\" data-card=\"{context.GetModel<GroupingViewModel>().Grouping.Key}\"",
                () => context.RenderAsync(new Shape("ColumnGrouping", context.Shape.Model))))
            .AddTemplate("ColumnContainer", context => RenderElementAsync(context, "class=\"row\"", context.RenderItemsAsync))
            .AddTemplate("Column", context => RenderElementAsync(context, $"class=\"{string.Join(' ', context.Shape.Classes)}\"", context.RenderItemsAsync))
            .AddTemplate("TestShape", context => RenderElementAsync(context, null, () =>
            {
                context.Write(context.GetModel<string>() ?? "TestShape");

                return ValueTask.CompletedTask;
            }));
    }

    public void Dispose() => _renderer.Dispose();

    #region Zone Shape Tests

    [Fact]
    public async Task Zone_Default_RenderAllShapes()
    {
        // Arrange
        var shapes = new List<Shape>
        {
            CreateTestShape("Shape1"),
            CreateTestShape("Shape2"),
            CreateTestShape("Shape3"),
        };

        // Act
        var html = await _renderer.RenderAsync(new Shape("Zone").AddRange(shapes));

        // Assert
        Assert.Contains("Shape1", html);
        Assert.Contains("Shape2", html);
        Assert.Contains("Shape3", html);
    }

    [Fact]
    public async Task Zone_EmptyCollection_ReturnsEmpty()
    {
        // Arrange
        var shapes = new List<Shape>();

        // Act
        var html = await _renderer.RenderAsync(new Shape("Zone").AddRange(shapes));

        // Assert
        Assert.Equal(string.Empty, html);
    }

    #endregion

    #region ContentZone Tests - No Grouping

    [Fact]
    public async Task ContentZone_OutGrouping_RenderDirectly()
    {
        // Arrange
        var shape = CreateTestShape("Test Content");

        var zone = new Shape("ContentZone");
        zone.Add(shape);

        // Act
        var html = await _renderer.RenderAsync(zone);

        // Assert
        Assert.NotEmpty(html);
        Assert.Contains("Test Content", html);
    }

    [Fact]
    public async Task ContentZone_EmptyShapes_ReturnsEmpty()
    {
        // Arrange
        var zone = new Shape("ContentZone");

        // Act
        var html = await _renderer.RenderAsync(zone);

        // Assert
        Assert.Equal(string.Empty, html);
    }

    [Fact]
    public async Task ContentZone_OutGrouping_PreservesExistingPositionOrder()
    {
        // Arrange
        var first = CreateTestShape("First");
        var second = CreateTestShape("Second");
        var third = CreateTestShape("Third");

        var zone = new Shape("ContentZone");
        zone.Add(third, "3");
        zone.Add(first, "1");
        zone.Add(second, "2");

        // Act
        var html = await _renderer.RenderAsync(zone);

        // Assert
        Assert.True(html.IndexOf("First", StringComparison.Ordinal) < html.IndexOf("Second", StringComparison.Ordinal));
        Assert.True(html.IndexOf("Second", StringComparison.Ordinal) < html.IndexOf("Third", StringComparison.Ordinal));
    }

    #endregion

    #region ContentZone Tests - Tab Grouping

    [Fact]
    public async Task ContentZone_MultipleTabs_CreatesTabContainer()
    {
        // Arrange
        var shape1 = CreateShapeWithTabGrouping("Tab1", "1");
        var shape2 = CreateShapeWithTabGrouping("Tab2", "2");
        var shape3 = CreateShapeWithTabGrouping("Tab1", "3");

        var zone = new Shape("ContentZone");
        zone.Id = "test-id";
        zone.Add(shape1);
        zone.Add(shape2);
        zone.Add(shape3);

        // Act
        var html = await _renderer.RenderAsync(zone);

        // Assert
        // Multiple tabs should create a container
        Assert.Contains("tab-container", html);
        Assert.Contains("Tab1", html);
        Assert.Contains("Tab2", html);
    }

    [Fact]
    public async Task ContentZone_SingleTab_RenderDirectlyWithoutTabContainer()
    {
        // Arrange
        var shape1 = CreateShapeWithTabGrouping("Tab1", "1");
        var shape2 = CreateShapeWithTabGrouping("Tab1", "2");

        var zone = new Shape("ContentZone");
        zone.Id = "test-id";
        zone.Add(shape1);
        zone.Add(shape2);

        // Act
        var html = await _renderer.RenderAsync(zone);

        // Assert
        // Should NOT create a tab container since there's only one tab
        Assert.DoesNotContain("tab-container", html);

        // Should NOT contain tab-specific markup
        Assert.DoesNotContain("class=\"tab\"", html);

        // Should render the shapes directly (proceeding to card grouping)
        Assert.Contains("Shape in Tab1", html);
    }

    [Fact]
    public async Task ContentZone_TabsWithPosition_OrderCorrectly()
    {
        // Arrange
        var shape1 = CreateShapeWithTabGrouping("Tab3", "5");
        var shape2 = CreateShapeWithTabGrouping("Tab1", "1");
        var shape3 = CreateShapeWithTabGrouping("Tab2", "2");

        var zone = new Shape("ContentZone");
        zone.Id = "test-id";
        zone.Add(shape1);
        zone.Add(shape2);
        zone.Add(shape3);

        // Act
        var html = await _renderer.RenderAsync(zone);

        // Assert
        // Verify the tabs are rendered in order based on position
        var tab1Index = html.IndexOf("Shape in Tab1", StringComparison.Ordinal);
        var tab2Index = html.IndexOf("Shape in Tab2", StringComparison.Ordinal);
        var tab3Index = html.IndexOf("Shape in Tab3", StringComparison.Ordinal);

        Assert.True(tab1Index >= 0, "Tab1 should be present in the output");
        Assert.True(tab2Index >= 0, "Tab2 should be present in the output");
        Assert.True(tab3Index >= 0, "Tab3 should be present in the output");
        Assert.True(tab1Index < tab2Index, "Tab1 should appear before Tab2");
        Assert.True(tab2Index < tab3Index, "Tab2 should appear before Tab3");
    }

    [Fact]
    public async Task ContentZone_TabsWithContentKey_HandlesDefault()
    {
        // Arrange
        var shape1 = CreateShapeWithTabGrouping("Tab1", "1");
        var shape2 = CreateShapeWithoutGrouping(); // This should go to "Content" key

        var zone = new Shape("ContentZone");
        zone.Id = "test-id";
        zone.Add(shape1);
        zone.Add(shape2);

        // Act
        var html = await _renderer.RenderAsync(zone);

        // Assert
        // Should create a tab container because we have multiple tabs (Content + Tab1)
        Assert.Contains("tab-container", html);

        // Should contain two tab divs
        var tabCount = Regex.Count(html, "<div class=\"tab\">");
        Assert.Equal(2, tabCount);

        // Should render the shape with explicit Tab1 grouping
        Assert.Contains("Shape in Tab1", html);

        // Should render the shape without grouping (it goes to default "Content" tab)
        Assert.Contains("TestShape", html);
    }

    #endregion

    #region CardGrouping Tests

    [Fact]
    public async Task CardGrouping_MultipleCards_CreatesCardContainer()
    {
        // Arrange
        var shape1 = CreateShapeWithCardGrouping("Card1", "1");
        var shape2 = CreateShapeWithCardGrouping("Card2", "2");
        var shape3 = CreateShapeWithCardGrouping("Card1", "3");

        var grouping = CreateGrouping(shape1, shape2, shape3);
        var viewModel = new GroupingViewModel
        {
            Identifier = "test-id",
            Grouping = grouping,
        };

        // Act
        var html = await _renderer.RenderAsync(new Shape("CardGrouping", viewModel));

        // Assert
        // Multiple cards should create a container
        Assert.Contains("card-container", html);
        Assert.Contains("<div>TestShape</div>", html);
    }

    [Fact]
    public async Task CardGrouping_SingleCard_CreatesCardContainer()
    {
        // Arrange
        var shape1 = CreateShapeWithCardGrouping("Card1", "1");
        var shape2 = CreateShapeWithCardGrouping("Card1", "2");

        var grouping = CreateGrouping(shape1, shape2);
        var viewModel = new GroupingViewModel
        {
            Identifier = "test-id",
            Grouping = grouping,
        };

        // Act
        var html = await _renderer.RenderAsync(new Shape("CardGrouping", viewModel));

        // Assert
        // A single card is still rendered as a card.
        Assert.Contains("card-container", html);
        Assert.Contains("data-card=\"Card1\"", html);
        Assert.Equal(2, html.Split("<div>TestShape</div>").Length - 1);
    }

    [Fact]
    public async Task CardGrouping_NoCard_ProceedToColumnGrouping()
    {
        // Arrange
        var shape1 = CreateTestShape("TestShape");
        var shape2 = CreateTestShape("TestShape");

        var grouping = CreateGrouping(shape1, shape2);
        var viewModel = new GroupingViewModel
        {
            Identifier = "test-id",
            Grouping = grouping,
        };

        // Act
        var html = await _renderer.RenderAsync(new Shape("CardGrouping", viewModel));

        // Assert
        // Shapes placed in no card render directly, without a card container.
        Assert.DoesNotContain("card-container", html);
        Assert.Contains("<div>TestShape</div>", html);
    }

    [Fact]
    public async Task CardGrouping_CardsWithPosition_OrderCorrectly()
    {
        // Arrange
        var shape1 = CreateShapeWithCardGrouping("Card3", "3");
        shape1.Model = "Shape in Card3";
        var shape2 = CreateShapeWithCardGrouping("Card1", "1");
        shape2.Model = "Shape in Card1";
        var shape3 = CreateShapeWithCardGrouping("Card2", "2");
        shape3.Model = "Shape in Card2";

        var grouping = CreateGrouping(shape1, shape2, shape3);
        var viewModel = new GroupingViewModel
        {
            Identifier = "test-id",
            Grouping = grouping,
        };

        // Act
        var html = await _renderer.RenderAsync(new Shape("CardGrouping", viewModel));

        // Assert
        // Cards should be ordered by position: Card1, Card2, Card3
        Assert.Contains("card-container", html);
        Assert.Contains("Shape in Card1", html);
        Assert.Contains("Shape in Card2", html);
        Assert.Contains("Shape in Card3", html);

        // Verify the cards are in order by position
        var card1Index = html.IndexOf("Shape in Card1", StringComparison.Ordinal);
        var card2Index = html.IndexOf("Shape in Card2", StringComparison.Ordinal);
        var card3Index = html.IndexOf("Shape in Card3", StringComparison.Ordinal);

        Assert.True(card1Index >= 0, "Card1 should be present in the output");
        Assert.True(card2Index >= 0, "Card2 should be present in the output");
        Assert.True(card3Index >= 0, "Card3 should be present in the output");
        Assert.True(card1Index < card2Index, "Card1 should appear before Card2");
        Assert.True(card2Index < card3Index, "Card2 should appear before Card3");
    }

    [Fact]
    public async Task CardGrouping_ContentKey_HandlesDefault()
    {
        // Arrange
        var shape1 = CreateShapeWithCardGrouping("Card1", "1");
        var shape2 = CreateShapeWithoutGrouping(); // Goes to "Content" key

        var grouping = CreateGrouping(shape1, shape2);
        var viewModel = new GroupingViewModel
        {
            Identifier = "test-id",
            Grouping = grouping,
        };

        // Act
        var html = await _renderer.RenderAsync(new Shape("CardGrouping", viewModel));

        // Assert
        // Should handle both grouped and ungrouped shapes
        Assert.Contains("card-container", html);
        Assert.Contains("<div>TestShape</div>", html);
        // Verify there are 2 shapes rendered
        var shapeCount = Regex.Count(html, "<div>TestShape</div>");
        Assert.Equal(2, shapeCount);
    }

    #endregion

    #region ColumnGrouping Tests

    [Fact]
    public async Task ColumnGrouping_MultipleColumns_CreatesColumnContainer()
    {
        // Arrange
        var shape1 = CreateShapeWithColumnGrouping("Col1", "1", null);
        var shape2 = CreateShapeWithColumnGrouping("Col2", "2", null);
        var shape3 = CreateShapeWithColumnGrouping("Col1", "3", null);

        var grouping = CreateGrouping(shape1, shape2, shape3);
        var viewModel = new GroupingViewModel
        {
            Identifier = "test-id",
            Grouping = grouping,
        };

        // Act
        var html = await _renderer.RenderAsync(new Shape("ColumnGrouping", viewModel));

        // Assert
        Assert.Contains("row", html); // Should contain Bootstrap row class
    }

    [Fact]
    public async Task ColumnGrouping_SameColumnName_CreatesSeparateColumns()
    {
        // Arrange - items with same column name each get their own column wrapper
        var shape1 = CreateShapeWithColumnGrouping("Col1", "1", null);
        var shape2 = CreateShapeWithColumnGrouping("Col1", "2", null);

        var grouping = CreateGrouping(shape1, shape2);
        var viewModel = new GroupingViewModel
        {
            Identifier = "test-id",
            Grouping = grouping,
        };

        // Act
        var html = await _renderer.RenderAsync(new Shape("ColumnGrouping", viewModel));

        // Assert
        // Each item should get its own column wrapper in a row
        Assert.Contains("row", html);
        Assert.Contains("ta-col-grouping", html);
        Assert.Contains("column-col1", html);
        // Verify there are 2 shapes rendered
        var shapeCount = Regex.Count(html, "<div>TestShape</div>");
        Assert.Equal(2, shapeCount);
        // Verify there are 2 separate column wrappers
        var colGroupCount = Regex.Count(html, "ta-col-grouping");
        Assert.Equal(2, colGroupCount);
    }

    [Fact]
    public async Task ColumnGrouping_ColumnsWithPosition_OrderCorrectly()
    {
        // Arrange
        var shape1 = CreateShapeWithColumnGrouping("Col3", "3", null);
        var shape2 = CreateShapeWithColumnGrouping("Col1", "1", null);
        var shape3 = CreateShapeWithColumnGrouping("Col2", "2", null);

        var grouping = CreateGrouping(shape1, shape2, shape3);
        var viewModel = new GroupingViewModel
        {
            Identifier = "test-id",
            Grouping = grouping,
        };

        // Act
        var html = await _renderer.RenderAsync(new Shape("ColumnGrouping", viewModel));

        // Assert
        // Columns should be ordered by position: Col1, Col2, Col3
        Assert.Contains("row", html);
        Assert.Contains("ta-col-grouping", html);
        Assert.Contains("column-col1", html);
        Assert.Contains("column-col2", html);
        Assert.Contains("column-col3", html);
        Assert.Contains("col-12 col-md", html);

        // Verify the columns are in order
        var col1Index = html.IndexOf("column-col1", StringComparison.Ordinal);
        var col2Index = html.IndexOf("column-col2", StringComparison.Ordinal);
        var col3Index = html.IndexOf("column-col3", StringComparison.Ordinal);

        Assert.True(col1Index >= 0, "Col1 should be present in the output");
        Assert.True(col2Index >= 0, "Col2 should be present in the output");
        Assert.True(col3Index >= 0, "Col3 should be present in the output");
        Assert.True(col1Index < col2Index, "Col1 should appear before Col2");
        Assert.True(col2Index < col3Index, "Col2 should appear before Col3");
    }

    [Fact]
    public async Task ColumnGrouping_WidthModifier_ApplyColumnClasses()
    {
        // Arrange
        var shape1 = CreateShapeWithColumnGrouping("Col1", "1", "6");
        var shape2 = CreateShapeWithColumnGrouping("Col2", "2", "6");

        var grouping = CreateGrouping(shape1, shape2);
        var viewModel = new GroupingViewModel
        {
            Identifier = "test-id",
            Grouping = grouping,
        };

        // Act
        var html = await _renderer.RenderAsync(new Shape("ColumnGrouping", viewModel));

        // Assert
        Assert.Contains("col-12 col-md-6", html); // Should contain Bootstrap column classes
    }

    [Fact]
    public async Task ColumnGrouping_BreakpointModifier_ApplyCorrectClasses()
    {
        // Arrange
        var shape1 = CreateShapeWithColumnGrouping("Col1", "1", "lg-4");
        var shape2 = CreateShapeWithColumnGrouping("Col2", "2", "lg-8");

        var grouping = CreateGrouping(shape1, shape2);
        var viewModel = new GroupingViewModel
        {
            Identifier = "test-id",
            Grouping = grouping,
        };

        // Act
        var html = await _renderer.RenderAsync(new Shape("ColumnGrouping", viewModel));

        // Assert
        Assert.Contains("col-12 col-lg-4", html);
        Assert.Contains("col-12 col-lg-8", html);
    }

    [Fact]
    public async Task ColumnGrouping_OutWidthModifier_ApplyDefaultClasses()
    {
        // Arrange
        var shape1 = CreateShapeWithColumnGrouping("Col1", "1", null);
        var shape2 = CreateShapeWithColumnGrouping("Col2", "2", null);

        var grouping = CreateGrouping(shape1, shape2);
        var viewModel = new GroupingViewModel
        {
            Identifier = "test-id",
            Grouping = grouping,
        };

        // Act
        var html = await _renderer.RenderAsync(new Shape("ColumnGrouping", viewModel));

        // Assert
        Assert.Contains("col-12 col-md", html); // Default classes
    }

    [Fact]
    public async Task ColumnGrouping_ContentKey_RenderNonColumnItemsOutsideRow()
    {
        // Arrange
        var shape1 = CreateShapeWithColumnGrouping("Col1", "1", null);
        var shape2 = CreateShapeWithoutGrouping(); // Goes to "Content" key

        var grouping = CreateGrouping(shape1, shape2);
        var viewModel = new GroupingViewModel
        {
            Identifier = "test-id",
            Grouping = grouping,
        };

        // Act
        var html = await _renderer.RenderAsync(new Shape("ColumnGrouping", viewModel));

        // Assert
        // Should create a row for column items only
        Assert.Contains("row", html);
        Assert.Contains("ta-col-grouping", html);
        Assert.Contains("column-col1", html);
        // Non-column items should NOT be inside the row as a "column-content" div
        Assert.DoesNotContain("column-content", html);
        // Both shapes should still be rendered
        var shapeCount = Regex.Count(html, "<div>TestShape</div>");
        Assert.Equal(2, shapeCount);
    }

    [Fact]
    public async Task ColumnGrouping_NonColumnItemsAfterColumns_RenderAfterRow()
    {
        // Arrange - column items first, then non-column item
        var shape1 = CreateShapeWithColumnGrouping("Left", "1", "4");
        var shape2 = CreateShapeWithColumnGrouping("Right", "2", "8");
        var shape3 = CreateShapeWithoutGrouping(); // Goes to "Content" key, after columns

        var grouping = CreateGrouping(shape1, shape2, shape3);
        var viewModel = new GroupingViewModel
        {
            Identifier = "test-id",
            Grouping = grouping,
        };

        // Act
        var html = await _renderer.RenderAsync(new Shape("ColumnGrouping", viewModel));

        // Assert
        // Should have a row with column items
        Assert.Contains("row", html);
        Assert.Contains("column-left", html);
        Assert.Contains("column-right", html);
        Assert.Contains("col-12 col-md-4", html);
        Assert.Contains("col-12 col-md-8", html);
        // Non-column item should NOT be in a column wrapper
        Assert.DoesNotContain("column-content", html);
        // Non-column item should appear after the row
        var lastShapeIndex = html.LastIndexOf("<div>TestShape</div>", StringComparison.Ordinal);
        Assert.True(lastShapeIndex > html.IndexOf("row", StringComparison.Ordinal), "Non-column shape should appear after the row starts");
    }

    [Fact]
    public async Task ColumnGrouping_NonColumnItemsBeforeColumns_RenderBeforeRow()
    {
        // Arrange - non-column item first, then column items
        var shape1 = CreateShapeWithoutGrouping(); // Goes to "Content" key, before columns
        var shape2 = CreateShapeWithColumnGrouping("Left", "1", "6");
        var shape3 = CreateShapeWithColumnGrouping("Right", "2", "6");

        var grouping = CreateGrouping(shape1, shape2, shape3);
        var viewModel = new GroupingViewModel
        {
            Identifier = "test-id",
            Grouping = grouping,
        };

        // Act
        var html = await _renderer.RenderAsync(new Shape("ColumnGrouping", viewModel));

        // Assert
        // Should have a row with column items
        Assert.Contains("row", html);
        Assert.Contains("column-left", html);
        Assert.Contains("column-right", html);
        // Non-column item should appear before the row
        var firstShapeIndex = html.IndexOf("<div>TestShape</div>", StringComparison.Ordinal);
        var rowIndex = html.IndexOf("row", StringComparison.Ordinal);
        Assert.True(firstShapeIndex < rowIndex, "Non-column shape should appear before the row");
    }

    [Fact]
    public async Task ColumnGrouping_Default_PreservesExistingPositionOrderForNonColumnItems()
    {
        // Arrange
        var beforeSecond = CreateTestShape("BeforeSecond");
        var beforeFirst = CreateTestShape("BeforeFirst");
        var column = CreateShapeWithColumnGrouping("Center", "1", null);
        var afterSecond = CreateTestShape("AfterSecond");
        var afterFirst = CreateTestShape("AfterFirst");

        var zone = new Shape("ContentZone");
        zone.Add(afterSecond, "5");
        zone.Add(column, "3");
        zone.Add(beforeSecond, "2");
        zone.Add(afterFirst, "4");
        zone.Add(beforeFirst, "1");

        var grouping = CreateGrouping([.. zone.Items]);
        var viewModel = new GroupingViewModel
        {
            Identifier = "test-id",
            Grouping = grouping,
        };

        // Act
        var html = await _renderer.RenderAsync(new Shape("ColumnGrouping", viewModel));

        // Assert
        Assert.True(html.IndexOf("BeforeFirst", StringComparison.Ordinal) < html.IndexOf("BeforeSecond", StringComparison.Ordinal));
        Assert.True(html.IndexOf("BeforeSecond", StringComparison.Ordinal) < html.IndexOf("row", StringComparison.Ordinal));
        Assert.True(html.LastIndexOf("AfterFirst", StringComparison.Ordinal) < html.LastIndexOf("AfterSecond", StringComparison.Ordinal));
    }

    #endregion

    #region Complex Grouping Scenarios

    [Fact]
    public async Task ContentZone_TabCardAndColumn_ProcessHierarchically()
    {
        // Arrange - Shapes with Tab -> Card -> Column hierarchy
        var shape1 = CreateShapeWithFullGrouping("Tab1", "1", "Card1", "1", "Col1", "1", "6");
        var shape2 = CreateShapeWithFullGrouping("Tab1", "1", "Card1", "1", "Col2", "2", "6");
        var shape3 = CreateShapeWithFullGrouping("Tab2", "2", "Card2", "1", "Col1", "1", null);

        var zone = new Shape("ContentZone");
        zone.Id = "test-id";
        zone.Add(shape1);
        zone.Add(shape2);
        zone.Add(shape3);

        // Act
        var html = await _renderer.RenderAsync(zone);

        // Assert
        // Should create tabs first, then cards within tabs, then columns within cards
        Assert.Contains("tab-container", html);
        Assert.Contains("class=\"tab\"", html);
        Assert.Contains("<div>TestShape</div>", html);

        // Verify there are 2 tabs (Tab1 and Tab2)
        var tabCount = Regex.Count(html, "<div class=\"tab\">");
        Assert.Equal(2, tabCount);

        // Verify there are 3 shapes rendered
        var shapeCount = Regex.Count(html, "<div>TestShape</div>");
        Assert.Equal(3, shapeCount);
    }

    [Fact]
    public async Task ContentZone_MixedGroupingLevels_HandlesCorrectly()
    {
        // Arrange - Some shapes with tabs, some without
        var shape1 = CreateShapeWithTabGrouping("Tab1", "1");
        var shape2 = CreateShapeWithCardGrouping("Card1", "1"); // No tab, just card
        var shape3 = CreateShapeWithColumnGrouping("Col1", "1", null); // No tab or card

        var zone = new Shape("ContentZone");
        zone.Id = "test-id";
        zone.Add(shape1);
        zone.Add(shape2);
        zone.Add(shape3);

        // Act
        var html = await _renderer.RenderAsync(zone);

        // Assert
        // Should handle mixed grouping levels gracefully
        Assert.Contains("tab-container", html);
        Assert.Contains("class=\"tab\"", html);

        // Should render the shape with explicit Tab1 grouping
        Assert.Contains("Shape in Tab1", html);

        // Should render all shapes (ungrouped shapes go to default "Content" tab)
        Assert.Contains("<div>TestShape</div>", html);

        // Verify there are 2 tabs (Content and Tab1)
        var tabCount = Regex.Count(html, "<div class=\"tab\">");
        Assert.Equal(2, tabCount);
    }

    #endregion

    #region Helper Methods

    private static async ValueTask RenderElementAsync(ShapeRenderContext context, string attributes, Func<ValueTask> content)
    {
        context.Write(new HtmlString(attributes is null ? "<div>" : $"<div {attributes}>"));
        await content();
        context.Write(new HtmlString("</div>"));
    }

    private static Shape CreateTestShape(string name) => new("TestShape", name) { Name = name };

    private static Shape CreateShapeWithoutGrouping() => new("TestShape");

    private static Shape CreateShapeWithTabGrouping(string tabName, string position)
        => new("TestShape", $"Shape in {tabName}") { Tab = Group(tabName, position) };

    private static Shape CreateShapeWithCardGrouping(string cardName, string position)
        => new("TestShape") { Card = Group(cardName, position) };

    private static Shape CreateShapeWithColumnGrouping(string columnName, string position, string width)
        => new("TestShape") { Column = Group(columnName, position, width) };

    private static Shape CreateShapeWithFullGrouping(
        string tabName, string tabPosition,
        string cardName, string cardPosition,
        string columnName, string columnPosition, string columnWidth)
        => new("TestShape")
        {
            Tab = Group(tabName, tabPosition),
            Card = Group(cardName, cardPosition),
            Column = Group(columnName, columnPosition, columnWidth),
        };

    private static string Group(string name, string position, string width = null)
        => $"{name}{(string.IsNullOrEmpty(width) ? null : $"_{width}")}{(string.IsNullOrEmpty(position) ? null : $";{position}")}";

    private static IGrouping<string, Shape> CreateGrouping(params Shape[] items)
        => items.ToLookup(_ => "TestGroup").First();

    #endregion
}
