using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.Admin.Models;
using OrchardCore.Admin.Services;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Theming;
using OrchardCore.Mvc.Utilities;

namespace OrchardCore.Admin;

/// <summary>
/// Adds the alternates that let a layout, a list or a column be overridden by a template.
/// </summary>
/// <remarks>
/// Alternates are evaluated last to first, so the most specific alternate is added last.
/// <list type="bullet">
/// <item><c>AdminList__{Layout}</c>, <c>AdminList__{Name}</c>, <c>AdminList__{Name}__{Layout}</c></item>
/// <item><c>AdminListCell__{Column}</c>, <c>AdminListCell__{Name}__{Column}</c></item>
/// <item><c>AdminListActions__{Layout}</c>, <c>AdminListActions__{Name}</c>, <c>AdminListActions__{Name}__{Layout}</c></item>
/// <item><c>AdminListToolbar__{Layout}</c>, <c>AdminListToolbar__{Name}</c>, <c>AdminListToolbar__{Name}__{Layout}</c>, and the same for <c>AdminListSearch</c></item>
/// </list>
/// </remarks>
public sealed class AdminListShapeTableProvider : ShapeTableProvider
{
    // The names of the lists, the layouts and the columns are declared in code, so these stay small.
    private static readonly AlternateCache<(string ShapeType, string ListName, string Layout)> s_alternates = new(static key =>
    {
        if (string.IsNullOrEmpty(key.ListName))
        {
            return [$"{key.ShapeType}__{key.Layout}"];
        }

        var listName = key.ListName.ToSafeName();

        return
        [
            $"{key.ShapeType}__{key.Layout}",
            $"{key.ShapeType}__{listName}",
            $"{key.ShapeType}__{listName}__{key.Layout}",
        ];
    });

    private static readonly AlternateCache<(string ListName, string Column)> s_cellAlternates = new(static key => string.IsNullOrEmpty(key.ListName)
        ? [$"{AdminListConstants.CellShapeType}__{key.Column}"]
        :
        [
            $"{AdminListConstants.CellShapeType}__{key.Column}",
            $"{AdminListConstants.CellShapeType}__{key.ListName.ToSafeName()}__{key.Column}",
        ]);

    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        builder.Describe(AdminListConstants.ShapeType)
            .OnDisplaying(async context =>
            {
                var list = context.Shape.GetModel<AdminListViewModel>();

                if (context.ServiceProvider?.GetService<AdminListBuilder>() is { } listBuilder)
                {
                    var cancellationToken = context.ServiceProvider.GetService<IHttpContextAccessor>()?.HttpContext?.RequestAborted ?? CancellationToken.None;
                    await listBuilder.BuildAsync(list, cancellationToken);
                }

                var layout = list.Layout ?? AdminListLayout.List;

                context.Shape.AddAlternates(s_alternates.Get((AdminListConstants.ShapeType, list.Name, layout.ToString())));

                AddRegionAlternates(list.Toolbar, list.Name, layout);
                AddRegionAlternates(list.Search, list.Name, layout);

                if (layout != AdminListLayout.List)
                {
                    await AddCellRenderingsAsync(context.ServiceProvider, list);
                }
                else if (!string.IsNullOrEmpty(list.Name))
                {
                    // The rows render their actions themselves in this layout, so they carry the name of the list.
                    foreach (var row in list.Rows ?? [])
                    {
                        row.SetArgument(AdminListConstants.ListNameArgument, list.Name);
                    }
                }

                AddLayoutSelector(context.ServiceProvider, list, layout);
            });

        builder.Describe(AdminListConstants.LayoutSelectorShapeType)
            .OnDisplaying(context =>
            {
                var selector = context.Shape.GetModel<AdminListLayoutSelectorViewModel>();
                var resolver = context.ServiceProvider.GetRequiredService<AdminListLayoutResolver>();

                selector.ShowSelector = resolver.AllowUserSelection;

                if (selector.ShowSelector)
                {
                    selector.Current ??= resolver.GetLayout(selector.ListName);
                    selector.ListUrl = resolver.GetLayoutUrl(AdminListLayout.List);
                    selector.GridUrl = resolver.GetLayoutUrl(AdminListLayout.Grid);
                }
            });

        builder.Describe(AdminListConstants.ActionsShapeType)
            .OnDisplaying(context =>
            {
                var actions = context.Shape.GetModel<AdminListActionsViewModel>();

                // The layout is resolved here, before the template is selected, so the alternates can depend on it.
                var layout = actions.Layout
                    ?? context.ServiceProvider?.GetService<IOptionsMonitor<AdminListOptions>>()?.CurrentValue.DefaultActionsLayout
                    ?? AdminListActionsLayout.Buttons;

                if (!Enum.IsDefined(layout))
                {
                    throw new InvalidOperationException($"The admin list actions layout '{layout}' is not a defined {nameof(AdminListActionsLayout)} value.");
                }

                actions.Layout = layout;
                context.Shape.AddAlternates(s_alternates.Get((AdminListConstants.ActionsShapeType, actions.ListName, layout.ToString())));
            });

        builder.Describe(AdminListConstants.CellShapeType)
            .OnDisplaying(context =>
            {
                var cell = context.Shape.GetModel<AdminListCellViewModel>();

                if (!string.IsNullOrEmpty(cell.Column?.Name))
                {
                    context.Shape.AddAlternates(s_cellAlternates.Get((cell.ListName, cell.Column.Name)));
                }
            });

        return ValueTask.CompletedTask;
    }

    // The toolbar and the search bar can be overridden for a layout, for a list, or for a list in a layout.
    private static void AddRegionAlternates(Shape region, string listName, AdminListLayout layout)
    {
        if (region?.Type is AdminListConstants.ToolbarShapeType or AdminListConstants.SearchShapeType)
        {
            region.AddAlternates(s_alternates.Get((region.Type, listName, layout.ToString())));
        }
    }

    // Tells the layouts with columns how to render the cells of each column: through an AdminListCell shape when a
    // template overrides them, otherwise directly.
    private static async Task AddCellRenderingsAsync(IServiceProvider services, AdminListViewModel list)
    {
        var themeManager = services?.GetService<IThemeManager>();
        var shapeTableManager = services?.GetService<IShapeTableManager>();

        if (themeManager is null || shapeTableManager is null || list.Columns is null)
        {
            return;
        }

        var shapeTable = await themeManager.GetShapeTableAsync(shapeTableManager);

        list.CellRenderings = list.Columns.Select(column => AdminListCellRenderings.Get(shapeTable, list.Name, column.Name)).ToArray();
    }

    // Offers the user the other layouts of this list, unless the page placed a selector itself or turned it off,
    // e.g. the features, which render one list per category and offer the layout once beside their filters.
    private static void AddLayoutSelector(IServiceProvider services, AdminListViewModel list, AdminListLayout layout)
    {
        if (string.IsNullOrEmpty(list.Name) ||
            !list.ShowLayoutSelector ||
            list.LayoutSelector is not null ||
            services?.GetService<AdminListLayoutResolver>() is not { AllowUserSelection: true })
        {
            return;
        }

        list.LayoutSelector = new Shape(AdminListConstants.LayoutSelectorShapeType, new AdminListLayoutSelectorViewModel
        {
            ListName = list.Name,
            Current = layout,
        });
    }
}
