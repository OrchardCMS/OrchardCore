using OrchardCore.Admin;
using OrchardCore.Admin.Models;
using OrchardCore.Admin.Services;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Implementation;
using OrchardCore.DisplayManagement.Shapes;
using OrchardCore.Environment.Extensions.Features;

namespace OrchardCore.Tests.Modules.OrchardCore.Admin;

public class AdminListShapeTableProviderTests
{
    [Fact]
    public async Task AdminList_AddsLayoutAndNameAlternates_MostSpecificLast()
    {
        var shape = new Shape();
        shape.Metadata.Type = AdminListConstants.ShapeType;
        shape.Properties["Name"] = "Contents";
        shape.Properties["Layout"] = AdminListLayout.Grid;

        await DisplayAsync(AdminListConstants.ShapeType, shape);

        Assert.Equal(
            ["AdminList__Grid", "AdminList__Contents", "AdminList__Contents__Grid"],
            shape.Metadata.Alternates.ToArray());
    }

    [Fact]
    public async Task AdminList_DefaultsToListLayout_WhenLayoutIsMissing()
    {
        var shape = new Shape();
        shape.Metadata.Type = AdminListConstants.ShapeType;

        await DisplayAsync(AdminListConstants.ShapeType, shape);

        Assert.Equal(["AdminList__List"], shape.Metadata.Alternates.ToArray());
    }

    [Fact]
    public async Task AdminListActions_AddsLayoutAndListAlternates()
    {
        var shape = new Shape();
        shape.Metadata.Type = AdminListConstants.ActionsShapeType;
        shape.Properties["ListName"] = "Contents";
        shape.Properties["Layout"] = AdminListActionsLayout.Menu;

        await DisplayAsync(AdminListConstants.ActionsShapeType, shape);

        Assert.Equal(
            ["AdminListActions__Menu", "AdminListActions__Contents", "AdminListActions__Contents__Menu"],
            shape.Metadata.Alternates.ToArray());
    }

    [Fact]
    public async Task AdminListActions_DefaultsToButtons_WithoutLayoutOrServices()
    {
        var shape = new Shape();
        shape.Metadata.Type = AdminListConstants.ActionsShapeType;

        await DisplayAsync(AdminListConstants.ActionsShapeType, shape);

        Assert.Equal(AdminListActionsLayout.Buttons, shape.Properties["Layout"]);
        Assert.Equal(["AdminListActions__Buttons"], shape.Metadata.Alternates.ToArray());
    }

    [Fact]
    public async Task AdminList_StampsItsNameOnEveryPartOfTheList()
    {
        var toolbar = new Shape();
        var search = new Shape();
        var pager = new Shape();
        var row = new Shape();
        var namedRow = new Shape();
        namedRow.Properties["ListName"] = "SomethingElse";

        var shape = new Shape();
        shape.Metadata.Type = AdminListConstants.ShapeType;
        shape.Properties["Name"] = "Contents";
        shape.Properties["Layout"] = AdminListLayout.Grid;
        shape.Properties["Toolbar"] = toolbar;
        shape.Properties["Search"] = search;
        shape.Properties["Pager"] = pager;
        shape.Properties["Rows"] = new List<IShape> { row, namedRow };

        await DisplayAsync(AdminListConstants.ShapeType, shape);

        Assert.Equal("Contents", toolbar.Properties["ListName"]);
        Assert.Equal("Contents", search.Properties["ListName"]);
        Assert.Equal("Contents", pager.Properties["ListName"]);
        Assert.Equal("Contents", row.Properties["ListName"]);

        // The layout rendering the list is stamped as well, so a part can be overridden for one layout.
        Assert.Equal("Grid", toolbar.Properties["ListLayout"]);
        Assert.Equal("Grid", search.Properties["ListLayout"]);
        Assert.Equal("Grid", row.Properties["ListLayout"]);

        // A part that already names a list keeps it, e.g. a list rendered inside another one.
        Assert.Equal("SomethingElse", namedRow.Properties["ListName"]);
    }

    [Fact]
    public async Task AdminListToolbarAndSearch_AddTheLayoutAndListAlternates()
    {
        var toolbar = new Shape();
        toolbar.Metadata.Type = AdminListConstants.ToolbarShapeType;
        toolbar.Properties["ListName"] = "Contents";
        toolbar.Properties["ListLayout"] = AdminListLayout.Grid;

        await DisplayAsync(AdminListConstants.ToolbarShapeType, toolbar);

        Assert.Equal(
            ["AdminListToolbar__Grid", "AdminListToolbar__Contents", "AdminListToolbar__Contents__Grid"],
            toolbar.Metadata.Alternates.ToArray());

        var search = new Shape();
        search.Metadata.Type = AdminListConstants.SearchShapeType;
        search.Properties["ListName"] = "Contents";
        search.Properties["ListLayout"] = AdminListLayout.Grid;

        await DisplayAsync(AdminListConstants.SearchShapeType, search);

        Assert.Equal(
            ["AdminListSearch__Grid", "AdminListSearch__Contents", "AdminListSearch__Contents__Grid"],
            search.Metadata.Alternates.ToArray());
    }

    [Fact]
    public async Task AdminListToolbar_AddsTheLayoutAlternate_WithoutAList()
    {
        var toolbar = new Shape();
        toolbar.Metadata.Type = AdminListConstants.ToolbarShapeType;
        toolbar.Properties["ListLayout"] = AdminListLayout.List;

        await DisplayAsync(AdminListConstants.ToolbarShapeType, toolbar);

        Assert.Equal(["AdminListToolbar__List"], toolbar.Metadata.Alternates.ToArray());
    }

    [Fact]
    public async Task AdminListActions_TakesTheListNameFromItsRow()
    {
        // A row template renders the actions without naming the list, which the row carries.
        var row = new Shape();
        row.Properties["ListName"] = "Contents";

        var shape = new Shape();
        shape.Metadata.Type = AdminListConstants.ActionsShapeType;
        shape.Properties["Row"] = row;
        shape.Properties["Layout"] = AdminListActionsLayout.Menu;

        await DisplayAsync(AdminListConstants.ActionsShapeType, shape);

        Assert.Equal(
            ["AdminListActions__Menu", "AdminListActions__Contents", "AdminListActions__Contents__Menu"],
            shape.Metadata.Alternates.ToArray());
    }

    [Fact]
    public async Task AdminListCell_AddsColumnAndListAlternates()
    {
        var shape = new Shape();
        shape.Metadata.Type = AdminListConstants.CellShapeType;
        shape.Properties["ListName"] = "Contents";
        shape.Properties["Column"] = new AdminListColumn { Name = "Actions" };

        await DisplayAsync(AdminListConstants.CellShapeType, shape);

        Assert.Equal(
            ["AdminListCell__Actions", "AdminListCell__Contents__Actions"],
            shape.Metadata.Alternates.ToArray());
    }

    [Fact]
    public async Task AdminListCell_AddsNoAlternates_WithoutColumn()
    {
        var shape = new Shape();
        shape.Metadata.Type = AdminListConstants.CellShapeType;

        await DisplayAsync(AdminListConstants.CellShapeType, shape);

        Assert.Empty(shape.Metadata.Alternates);
    }

    [Fact]
    public async Task AdminListActions_WithoutLayout_UsesTheConfiguredActionsLayout()
    {
        var shape = new Shape();
        shape.Metadata.Type = AdminListConstants.ActionsShapeType;

        using var services = new ServiceCollection()
            .AddSingleton(Mock.Of<IOptionsMonitor<AdminListOptions>>(m => m.CurrentValue == new AdminListOptions { DefaultActionsLayout = AdminListActionsLayout.Menu }))
            .BuildServiceProvider();

        await DisplayAsync(AdminListConstants.ActionsShapeType, shape, services);

        Assert.Equal(AdminListActionsLayout.Menu, shape.Properties["Layout"]);
        Assert.Equal(["AdminListActions__Menu"], shape.Metadata.Alternates.ToArray());
    }

    [Theory]
    [InlineData(AdminListActionsLayout.Buttons)]
    [InlineData(AdminListActionsLayout.Menu)]
    [InlineData(AdminListActionsLayout.SplitButton)]
    public async Task AdminListActions_ExplicitLayout_OverridesConfiguration(AdminListActionsLayout layout)
    {
        var shape = new Shape();
        shape.Metadata.Type = AdminListConstants.ActionsShapeType;
        shape.Properties["Layout"] = layout;
        using var services = new ServiceCollection()
            .AddSingleton(Mock.Of<IOptionsMonitor<AdminListOptions>>(monitor => monitor.CurrentValue ==
                new AdminListOptions { DefaultActionsLayout = AdminListActionsLayout.Menu }))
            .BuildServiceProvider();

        await DisplayAsync(AdminListConstants.ActionsShapeType, shape, services);

        Assert.Equal(layout, shape.Properties["Layout"]);
        Assert.Equal([$"AdminListActions__{layout}"], shape.Metadata.Alternates.ToArray());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AdminListActions_UndefinedLayout_Throws(bool explicitLayout)
    {
        var shape = new Shape();
        shape.Metadata.Type = AdminListConstants.ActionsShapeType;
        if (explicitLayout)
        {
            shape.Properties["Layout"] = (AdminListActionsLayout)42;
        }

        using var services = new ServiceCollection()
            .AddSingleton(Mock.Of<IOptionsMonitor<AdminListOptions>>(monitor => monitor.CurrentValue ==
                new AdminListOptions { DefaultActionsLayout = (AdminListActionsLayout)42 }))
            .BuildServiceProvider();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            DisplayAsync(AdminListConstants.ActionsShapeType, shape, services));
    }

    [Theory]
    [InlineData("Buttons")]
    [InlineData("Icons")]
    [InlineData(42)]
    public async Task AdminListActions_NonEnumLayout_ThrowsInsteadOfUsingDefault(object layout)
    {
        var shape = new Shape();
        shape.Metadata.Type = AdminListConstants.ActionsShapeType;
        shape.Properties["Layout"] = layout;

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            DisplayAsync(AdminListConstants.ActionsShapeType, shape));
    }

    [Fact]
    public async Task AdminList_SiteLetsUsersChoose_OffersTheOtherLayouts()
    {
        var shape = CreateNamedList();

        using var services = CreateSelectorServices();
        await DisplayAsync(AdminListConstants.ShapeType, shape, services);

        var selector = Assert.IsAssignableFrom<IShape>(shape.Properties["LayoutSelector"]);
        await DisplayAsync(AdminListConstants.LayoutSelectorShapeType, (Shape)selector, services);
        Assert.Equal("Contents", selector.Properties["ListName"]);
        Assert.Equal(AdminListLayout.Grid, selector.Properties["Current"]);
        Assert.Equal("/Admin/Contents?layout=List", selector.Properties["ListUrl"]);
        Assert.Equal("/Admin/Contents?layout=Grid", selector.Properties["GridUrl"]);
        Assert.Equal(true, selector.Properties["ShowSelector"]);
    }

    [Fact]
    public async Task AdminList_PageTurnsTheSelectorOff_OffersNoLayout()
    {
        var shape = CreateNamedList();
        shape.Properties["ShowLayoutSelector"] = false;

        await DisplayAsync(AdminListConstants.ShapeType, shape, CreateSelectorServices());

        Assert.False(shape.Properties.ContainsKey("LayoutSelector"));
    }

    private static Shape CreateNamedList()
    {
        var shape = new Shape();
        shape.Metadata.Type = AdminListConstants.ShapeType;
        shape.Properties["Name"] = "Contents";
        shape.Properties["Layout"] = AdminListLayout.Grid;

        return shape;
    }

    private static ServiceProvider CreateSelectorServices()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Path = "/Admin/Contents";

        return new ServiceCollection()
            .AddSingleton(Mock.Of<IOptionsMonitor<AdminListOptions>>(monitor => monitor.CurrentValue ==
                new AdminListOptions { AllowUserSelection = true }))
            .AddSingleton<IHttpContextAccessor>(new HttpContextAccessor { HttpContext = httpContext })
            .AddSingleton(Options.Create(new AdminCookieOptions { ListLayout = AdminCookieOptions.DefaultListLayout }))
            .AddSingleton<AdminListLayoutPreference>()
            .AddSingleton<AdminListLayoutResolver>()
            .AddSingleton<IShapeFactory, TestShapeFactory>()
            .BuildServiceProvider();
    }

    private static async Task DisplayAsync(string shapeType, Shape shape, IServiceProvider services = null)
    {
        var feature = new Mock<IFeatureInfo>();
        feature.Setup(f => f.Id).Returns("OrchardCore.Admin");

        var builder = new ShapeTableBuilder(feature.Object);
        await new AdminListShapeTableProvider().DiscoverAsync(builder);

        var descriptor = new ShapeDescriptor { ShapeType = shapeType };

        foreach (var alteration in builder.BuildAlterations().Where(a => a.ShapeType == shapeType))
        {
            alteration.Alter(descriptor);
        }

        var context = new ShapeDisplayContext { Shape = shape, ServiceProvider = services };

        foreach (var displaying in descriptor.DisplayingAsync)
        {
            await displaying(context);
        }
    }

    private sealed class TestShapeFactory : IShapeFactory
    {
        public dynamic New => this;

        public async ValueTask<IShape> CreateAsync(
            string shapeType,
            Func<ValueTask<IShape>> shapeFactory,
            Action<ShapeCreatingContext> creating,
            Action<ShapeCreatedContext> created)
        {
            var shape = await shapeFactory();
            shape.Metadata.Type = shapeType;

            created?.Invoke(new ShapeCreatedContext
            {
                Shape = shape,
                ShapeFactory = this,
                ShapeType = shapeType,
            });

            return shape;
        }
    }
}
