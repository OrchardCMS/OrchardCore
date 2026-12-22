using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.ViewModels;
using OrchardCore.Modules;
using OrchardCore.Mvc.Utilities;

namespace OrchardCore.DisplayManagement.Zones;

[Feature(Application.DefaultFeatureId)]
public sealed class ZoneShapes : IShapeAttributeProvider
{
    // By convention all placement delimiters default to the name 'Content' when not specified during placement.
    private const string ContentKey = TabAndCardNames.Default;

    [Shape]
    public static ValueTask Zone(ShapeRenderContext context) => context.RenderItemsAsync();

    [Shape]
    public static ValueTask ContentZone(ShapeRenderContext context)
    {
        var items = context.Shape.Items;

        foreach (var item in items)
        {
            if (item.Tab.HasValue || item.Card.HasValue || item.Column.HasValue)
            {
                return RenderGroupsAsync(context, items);
            }
        }

        // When there is no grouping metadata on any shapes just render the Zone.
        return context.RenderItemsAsync();
    }

    private static ValueTask RenderGroupsAsync(ShapeRenderContext context, IReadOnlyList<Shape> items)
    {
        // Process Tabs first, then Cards, then Columns.
        var identifier = context.Shape.Id ?? string.Empty;
        var groupings = items.ToLookup(static item => item.Tab.HasValue ? item.Tab.Name : ContentKey);

        if (groupings.Count == 1)
        {
            // Evaluate for cards.
            return context.RenderAsync(new Shape("CardGrouping", new GroupingViewModel
            {
                Identifier = identifier,
                Grouping = groupings.First(),
            }));
        }

        var orderedGroupings = OrderGroupings(groupings, static item => item.Tab);
        var container = new Shape("TabContainer", new GroupingsViewModel
        {
            Identifier = identifier,
            Groupings = orderedGroupings,
        });

        container.Classes.Add("accordion");

        foreach (var grouping in orderedGroupings)
        {
            container.Add(CreateGroup("Tab", identifier, grouping));
        }

        return context.RenderAsync(container);
    }

    [Shape]
    public static ValueTask CardGrouping(ShapeRenderContext context)
    {
        var model = context.GetModel<GroupingViewModel>();
        var groupings = model.Grouping.ToLookup(static item => item.Card.HasValue ? item.Card.Name : ContentKey);

        // A single card is rendered too, unless it is the default group of the shapes placed in no card.
        if (groupings.Count == 1 && groupings.First().Key == ContentKey)
        {
            // Evaluate for columns.
            return context.RenderAsync(new Shape("ColumnGrouping", new GroupingViewModel
            {
                Identifier = model.Identifier,
                Grouping = model.Grouping,
            }));
        }

        var container = new Shape("CardContainer", new GroupViewModel { Identifier = model.Identifier });

        container.Classes.Add("accordion");

        foreach (var grouping in OrderGroupings(groupings, static item => item.Card))
        {
            container.Add(CreateGroup("Card", model.Identifier, grouping, model.InTabPane));
        }

        return context.RenderAsync(container);
    }

    [Shape]
    public static async ValueTask ColumnGrouping(ShapeRenderContext context)
    {
        var model = context.GetModel<GroupingViewModel>();

        // The enumeration of the grouping already preserves the ordering of the items.
        var items = model.Grouping.ToArray();
        var firstColumn = Array.FindIndex(items, static item => item.Column.HasValue);

        // The columns are rendered in a row, and the other items outside of the row, before it when they are placed
        // before the first column.
        for (var i = 0; i < (firstColumn < 0 ? items.Length : firstColumn); i++)
        {
            await context.RenderAsync(items[i]);
        }

        if (firstColumn < 0)
        {
            return;
        }

        var container = new Shape("ColumnContainer", new GroupViewModel { Identifier = model.Identifier });

        foreach (var item in items
            .Where(static item => item.Column.HasValue)
            .OrderBy(static item => item.Column.Position, FlatPositionComparer.Instance))
        {
            var column = new Shape("Column", new GroupViewModel { Identifier = model.Identifier });

            column.Classes.Add("ta-col-grouping");
            column.Classes.Add("column-" + item.Column.Name.HtmlClassify());
            column.Classes.Add(GetColumnClasses(item.Column.Width));

            container.Add(column.Add(item));
        }

        await context.RenderAsync(container);

        for (var i = firstColumn; i < items.Length; i++)
        {
            if (!items[i].Column.HasValue)
            {
                await context.RenderAsync(items[i]);
            }
        }
    }

    // To adjust this breakpoint apply a modifier of lg-3 to every column.
    private static string GetColumnClasses(string width)
    {
        if (string.IsNullOrEmpty(width))
        {
            return "col-12 col-md";
        }

        // When the modifier also has a - assume it is providing a breakpointed class.
        // Otherwise assume a default md breakpoint.
        return width.Contains('-') ? "col-12 col-" + width : "col-12 col-md-" + width;
    }

    private static Shape CreateGroup(string shapeType, string identifier, IGrouping<string, Shape> grouping, bool inTabPane = false)
        => new Shape(shapeType, new GroupingViewModel
        {
            Identifier = identifier,
            Grouping = grouping,
            InTabPane = inTabPane,
        }).AddRange(grouping);

    // The position of a group is the first one that its shapes define.
    private static IGrouping<string, Shape>[] OrderGroupings(ILookup<string, Shape> groupings, Func<Shape, GroupingMetadata> getGrouping)
        => groupings
            .OrderBy(
                grouping => grouping.Select(getGrouping).FirstOrDefault(static metadata => !string.IsNullOrEmpty(metadata.Position)).Position,
                FlatPositionComparer.Instance)
            .ToArray();
}

public sealed class ZoneShapesTableProvider : ShapeTableProvider
{
    private static readonly AlternateCache<string> s_alternates = new(static zone => ["Zone__" + zone]);

    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        builder.Describe("Zone")
            .OnDisplaying(static context =>
            {
                if (context.Shape.Name is { Length: > 0 } name)
                {
                    context.Shape.AddAlternates(s_alternates.Get(name));
                }
            });

        return ValueTask.CompletedTask;
    }
}
