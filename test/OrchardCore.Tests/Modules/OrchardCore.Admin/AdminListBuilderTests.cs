using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Options;
using OrchardCore.Admin;
using OrchardCore.Admin.Models;
using OrchardCore.Admin.Services;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.Navigation;

namespace OrchardCore.Tests.Modules.OrchardCore.Admin;

public class AdminListBuilderTests
{
    [Theory]
    [InlineData(AdminListLayout.List, true, "SummaryAdmin")]
    [InlineData(AdminListLayout.Grid, true, "SummaryAdminGrid")]
    [InlineData(AdminListLayout.Grid, false, "SummaryAdmin")]
    public async Task BuildAsync_ContextItems_BuildsSelectedDisplayTypeOnce(AdminListLayout layout, bool hasColumns, string displayType)
    {
        var row = new Shape("Test");
        var display = new Mock<IAdminListItemDisplayManager<string>>();
        display.Setup(manager => manager.BuildDisplayAsync("item", It.IsAny<IUpdateModel>(), displayType))
            .ReturnsAsync(row);
        using var services = CreateServices(display.Object);
        var (builder, _, _) = CreateBuilder(services, hasColumns ? _columns : [], layout);
        var list = CreateList(new AdminListContext<string> { Source = ["item"] });
        display.VerifyNoOtherCalls();

        await builder.BuildAsync(list, TestContext.Current.CancellationToken);
        await builder.BuildAsync(list, TestContext.Current.CancellationToken);

        Assert.Same(row, Assert.Single(list.Rows));
        Assert.Equal(1, list.Toolbar.GetModel<AdminListToolbarViewModel>().ItemsCount);
        display.Verify(manager => manager.BuildDisplayAsync("item", It.IsAny<IUpdateModel>(), displayType), Times.Once);
    }

    [Fact]
    public async Task BuildAsync_DisplayManagerFailure_PropagatesWithoutInitializing()
    {
        var display = new Mock<IAdminListItemDisplayManager<string>>();
        display.Setup(manager => manager.BuildDisplayAsync("item", It.IsAny<IUpdateModel>(), "SummaryAdmin"))
            .ThrowsAsync(new InvalidOperationException("Row failed"));
        using var services = CreateServices(display.Object);
        var (builder, _, _) = CreateBuilder(services, [], AdminListLayout.List);
        var list = CreateList(new AdminListContext<string> { Source = ["item"] });

        await Assert.ThrowsAsync<InvalidOperationException>(() => builder.BuildAsync(list, TestContext.Current.CancellationToken));

        Assert.Null(list.Rows);
    }

    [Fact]
    public async Task BuildAsync_UndefinedLayout_Throws()
    {
        using var services = CreateServices();
        var (builder, _, _) = CreateBuilder(services, _columns, AdminListLayout.List);
        var list = CreateList(new AdminListContext { Layout = (AdminListLayout)42 });

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => builder.BuildAsync(list, TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(AdminListLayout.List, false, false)]
    [InlineData(AdminListLayout.Grid, false, true)]
    [InlineData(AdminListLayout.List, true, true)]
    public async Task BuildAsync_LayoutAndSelection_BuildsColumnsOnlyWhenNeeded(AdminListLayout layout, bool allowSelection, bool buildsColumns)
    {
        using var services = CreateServices();
        var (builder, _, columnsBuilder) = CreateBuilder(services, _columns, layout, allowSelection);
        var list = CreateList(new AdminListContext());
        var columns = new[] { new AdminListColumn { Name = "FromView" } };
        list.Columns = columns;

        await builder.BuildAsync(list, TestContext.Current.CancellationToken);
        await builder.BuildAsync(list, TestContext.Current.CancellationToken);

        Assert.Equal(layout, list.Layout);
        columnsBuilder.Verify(value => value.BuildColumnsAsync("Contents", columns,
            It.IsAny<IReadOnlyDictionary<string, object>>(), TestContext.Current.CancellationToken),
            buildsColumns ? Times.Once() : Times.Never());
        Assert.Equal(buildsColumns, list.ShowLayoutSelector);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task BuildAsync_NoColumns_FallsBackWithoutSavingPreference(bool allowSelection)
    {
        using var services = CreateServices();
        var (builder, http, _) = CreateBuilder(services, [], AdminListLayout.Grid, allowSelection);
        var list = CreateList(new AdminListContext());

        await builder.BuildAsync(list, TestContext.Current.CancellationToken);

        Assert.Equal(AdminListLayout.List, list.Layout);
        Assert.False(list.ShowLayoutSelector);
        Assert.False(http.Response.Headers.ContainsKey("Set-Cookie"));
    }

    [Fact]
    public async Task BuildAsync_ForcedListWithoutSelector_SkipsColumnsAndPreference()
    {
        using var services = CreateServices();
        var (builder, http, columnsBuilder) = CreateBuilder(services, _columns, AdminListLayout.Grid, true);
        var list = CreateList(new AdminListContext
        {
            Layout = AdminListLayout.List,
            ShowLayoutSelector = false,
        });

        await builder.BuildAsync(list, TestContext.Current.CancellationToken);

        Assert.Equal(AdminListLayout.List, list.Layout);
        Assert.False(list.ShowLayoutSelector);
        Assert.False(http.Response.Headers.ContainsKey("Set-Cookie"));
        columnsBuilder.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task BuildAsync_SharedContext_PassesEachNameAndDataToProviders()
    {
        using var services = CreateServices();
        var (builder, _, columnsBuilder) = CreateBuilder(services, _columns, AdminListLayout.Grid);
        var context = new AdminListContext();
        context.Data["ContentTypes"] = new[] { "BlogPost" };
        var first = CreateList(context, "First");
        var second = CreateList(context, "Second");

        await builder.BuildAsync(first, TestContext.Current.CancellationToken);
        await builder.BuildAsync(second, TestContext.Current.CancellationToken);

        Assert.NotSame(first, second);
        foreach (var name in new[] { "First", "Second" })
        {
            columnsBuilder.Verify(value => value.BuildColumnsAsync(name, It.IsAny<IEnumerable<AdminListColumn>>(),
                context.Data, TestContext.Current.CancellationToken), Times.Once);
        }
    }

    [Fact]
    public async Task BuildAsync_Grid_PreservesRowOrder()
    {
        var first = new Shape("Test");
        var second = new Shape("Test");
        var display = new Mock<IAdminListItemDisplayManager<string>>();
        display.Setup(manager => manager.BuildDisplayAsync("first", It.IsAny<IUpdateModel>(), "SummaryAdminGrid")).ReturnsAsync(first);
        display.Setup(manager => manager.BuildDisplayAsync("second", It.IsAny<IUpdateModel>(), "SummaryAdminGrid")).ReturnsAsync(second);
        using var services = CreateServices(display.Object);
        var (builder, _, _) = CreateBuilder(services, _columns, AdminListLayout.Grid);
        var list = CreateList(new AdminListContext<string> { Source = ["first", "second"] });

        await builder.BuildAsync(list, TestContext.Current.CancellationToken);

        Assert.Equal([first, second], list.Rows);
    }

    [Theory]
    [InlineData(5, 25, 3, 10, 21, 25)]
    [InlineData(2, null, 1, 10, 1, 2)]
    [InlineData(0, null, 1, 10, 0, 0)]
    public async Task BuildAsync_Toolbar_CountsItemsAndPager(int count, int? total, int page, int size, int start, int end)
    {
        var display = new Mock<IAdminListItemDisplayManager<string>>();
        display.Setup(manager => manager.BuildDisplayAsync(It.IsAny<string>(), It.IsAny<IUpdateModel>(), "SummaryAdmin")).ReturnsAsync(() => new Shape("Test"));
        using var services = CreateServices(display.Object);
        var (builder, _, _) = CreateBuilder(services, [], AdminListLayout.List);
        var pager = new Shape("Pager", new PagerViewModel { TotalItemCount = total ?? 0, Page = page, PageSize = size });
        var bulkActions = new List<SelectListItem> { new("Delete", "Remove") };
        var filters = new Shape("Test");
        var list = CreateList(new AdminListContext<string>
        {
            Source = Enumerable.Repeat("item", count),
            Pager = total.HasValue ? pager : null,
            BulkActions = bulkActions,
            ToolbarActions = filters,
            ShowSelectAll = false,
        });

        await builder.BuildAsync(list, TestContext.Current.CancellationToken);

        Assert.Equal(AdminListConstants.ToolbarShapeType, list.Toolbar.Type);

        var toolbar = list.Toolbar.GetModel<AdminListToolbarViewModel>();
        Assert.Equal(count, toolbar.ItemsCount);
        Assert.Equal(total ?? count, toolbar.TotalItemCount);
        Assert.Equal(start, toolbar.StartIndex);
        Assert.Equal(end, toolbar.EndIndex);
        Assert.False(toolbar.ShowSelectAll);
        Assert.Same(bulkActions, toolbar.BulkActions);
        Assert.Same(filters, toolbar.Actions);
    }

    [Theory]
    [InlineData("Header")]
    [InlineData("Toolbar")]
    [InlineData("None")]
    public async Task BuildAsync_CustomOrDisabledToolbar_DoesNotBuildDefault(string mode)
    {
        using var services = CreateServices();
        var (builder, _, _) = CreateBuilder(services, [], AdminListLayout.List);
        var region = new Shape("Test");
        var list = CreateList(new AdminListContext
        {
            Header = mode == "Header" ? region : null,
            Toolbar = mode == "Toolbar" ? region : null,
            ShowToolbar = mode != "None",
        });

        await builder.BuildAsync(list, TestContext.Current.CancellationToken);

        Assert.Same(mode == "Toolbar" ? region : null, list.Toolbar);
    }

    private static readonly AdminListColumn[] _columns =
    [
        new() { Name = "Title", Position = "10" },
        AdminListColumns.Actions(new("Actions", "Actions")),
    ];

    private static ServiceProvider CreateServices(IAdminListItemDisplayManager<string> display = null)
        => new ServiceCollection()
            .AddSingleton(display ?? Mock.Of<IAdminListItemDisplayManager<string>>())
            .AddSingleton(Mock.Of<IUpdateModelAccessor>())
            .BuildServiceProvider();

    private static (AdminListBuilder Builder, HttpContext HttpContext, Mock<IAdminListColumnsBuilder> ColumnsBuilder) CreateBuilder(
        IServiceProvider services, IEnumerable<AdminListColumn> columns, AdminListLayout layout, bool allowSelection = false)
    {
        var http = new DefaultHttpContext();
        http.Request.QueryString = QueryString.Create("layout", layout.ToString());
        var accessor = new HttpContextAccessor { HttpContext = http };
        var options = Mock.Of<IOptionsMonitor<AdminListOptions>>(monitor => monitor.CurrentValue ==
            new AdminListOptions { DefaultLayout = layout, AllowUserSelection = allowSelection });
        var resolver = new AdminListLayoutResolver(options, accessor, new AdminListLayoutPreference(accessor, Options.Create(new AdminCookieOptions { ListLayout = AdminCookieOptions.DefaultListLayout })));
        var columnsBuilder = new Mock<IAdminListColumnsBuilder>();
        columnsBuilder.Setup(value => value.BuildColumnsAsync(It.IsAny<string>(), It.IsAny<IEnumerable<AdminListColumn>>(),
                It.IsAny<IReadOnlyDictionary<string, object>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string name, IEnumerable<AdminListColumn> _, IReadOnlyDictionary<string, object> data, CancellationToken _) =>
                new AdminListColumnsContext(name, columns, data));
        return (new AdminListBuilder(resolver, columnsBuilder.Object, options,
            NullLogger<AdminListBuilder>.Instance, new AdminListRowBuilder(services)), http, columnsBuilder);
    }

    private static AdminListViewModel CreateList(AdminListContext context, string name = "Contents")
        => new(context) { Name = name };
}
