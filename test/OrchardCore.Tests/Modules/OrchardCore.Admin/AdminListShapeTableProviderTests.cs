using OrchardCore.Admin;
using OrchardCore.Admin.Models;
using OrchardCore.Admin.Services;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.Environment.Extensions.Features;

namespace OrchardCore.Tests.Modules.OrchardCore.Admin;

public class AdminListShapeTableProviderTests
{
    [Fact]
    public async Task DisplayingAsync_AdminList_AddsLayoutAndNameAlternatesMostSpecificLast()
    {
        var shape = CreateList("Contents", AdminListLayout.Grid);

        await DisplayingAsync(shape);

        Assert.Equal(["AdminList__Grid", "AdminList__Contents", "AdminList__Contents__Grid"], shape.Alternates);
    }

    [Fact]
    public async Task DisplayingAsync_AdminListWithoutLayout_DefaultsToListLayout()
    {
        var shape = CreateList(name: null, layout: null);

        await DisplayingAsync(shape);

        Assert.Equal(["AdminList__List"], shape.Alternates);
    }

    [Fact]
    public async Task DisplayingAsync_ListLayout_NamesTheListOnItsRows()
    {
        var row = new Shape("Content_SummaryAdmin");
        var shape = CreateList("Contents", AdminListLayout.List);
        shape.GetModel<AdminListViewModel>().Rows = [row];

        await DisplayingAsync(shape);

        Assert.Equal("Contents", row.Arguments[AdminListConstants.ListNameArgument]);
    }

    [Theory]
    [InlineData(AdminListConstants.ToolbarShapeType)]
    [InlineData(AdminListConstants.SearchShapeType)]
    public async Task DisplayingAsync_AdminList_AddsTheAlternatesOfItsToolbarAndSearch(string shapeType)
    {
        var region = new Shape(shapeType);
        var shape = CreateList("Contents", AdminListLayout.Grid);
        var list = shape.GetModel<AdminListViewModel>();

        if (shapeType == AdminListConstants.ToolbarShapeType)
        {
            list.Toolbar = region;
        }
        else
        {
            list.Search = region;
        }

        await DisplayingAsync(shape);

        Assert.Equal([$"{shapeType}__Grid", $"{shapeType}__Contents", $"{shapeType}__Contents__Grid"], region.Alternates);
    }

    [Fact]
    public async Task DisplayingAsync_AdminListWithoutName_OnlyAddsTheLayoutAlternateOfItsToolbar()
    {
        var toolbar = new Shape(AdminListConstants.ToolbarShapeType);
        var shape = CreateList(name: null, AdminListLayout.List);
        shape.GetModel<AdminListViewModel>().Toolbar = toolbar;

        await DisplayingAsync(shape);

        Assert.Equal(["AdminListToolbar__List"], toolbar.Alternates);
    }

    [Fact]
    public async Task DisplayingAsync_AdminListWithACustomToolbar_KeepsItsAlternates()
    {
        var toolbar = new Shape("CustomToolbar");
        var shape = CreateList("Contents", AdminListLayout.Grid);
        shape.GetModel<AdminListViewModel>().Toolbar = toolbar;

        await DisplayingAsync(shape);

        Assert.Empty(toolbar.Alternates);
    }

    [Fact]
    public async Task DisplayingAsync_AdminListActions_AddsLayoutAndListAlternates()
    {
        var shape = new Shape(AdminListConstants.ActionsShapeType, new AdminListActionsViewModel
        {
            ListName = "Contents",
            Layout = AdminListActionsLayout.Menu,
        });

        await DisplayingAsync(shape);

        Assert.Equal(["AdminListActions__Menu", "AdminListActions__Contents", "AdminListActions__Contents__Menu"], shape.Alternates);
    }

    [Fact]
    public async Task DisplayingAsync_AdminListActionsWithoutLayoutOrServices_DefaultsToButtons()
    {
        var shape = new Shape(AdminListConstants.ActionsShapeType, new AdminListActionsViewModel());

        await DisplayingAsync(shape);

        Assert.Equal(AdminListActionsLayout.Buttons, shape.GetModel<AdminListActionsViewModel>().Layout);
        Assert.Equal(["AdminListActions__Buttons"], shape.Alternates);
    }

    [Fact]
    public async Task DisplayingAsync_AdminListActionsWithoutLayout_UsesTheConfiguredOne()
    {
        var shape = new Shape(AdminListConstants.ActionsShapeType, new AdminListActionsViewModel());
        using var services = CreateServices(new AdminListOptions { DefaultActionsLayout = AdminListActionsLayout.Menu });

        await DisplayingAsync(shape, services);

        Assert.Equal(AdminListActionsLayout.Menu, shape.GetModel<AdminListActionsViewModel>().Layout);
        Assert.Equal(["AdminListActions__Menu"], shape.Alternates);
    }

    [Theory]
    [InlineData(AdminListActionsLayout.Buttons)]
    [InlineData(AdminListActionsLayout.Menu)]
    [InlineData(AdminListActionsLayout.SplitButton)]
    public async Task DisplayingAsync_AdminListActionsWithLayout_OverridesTheConfiguredOne(AdminListActionsLayout layout)
    {
        var shape = new Shape(AdminListConstants.ActionsShapeType, new AdminListActionsViewModel { Layout = layout });
        using var services = CreateServices(new AdminListOptions { DefaultActionsLayout = AdminListActionsLayout.Menu });

        await DisplayingAsync(shape, services);

        Assert.Equal(layout, shape.GetModel<AdminListActionsViewModel>().Layout);
        Assert.Equal([$"AdminListActions__{layout}"], shape.Alternates);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DisplayingAsync_AdminListActionsWithUndefinedLayout_Throws(bool explicitLayout)
    {
        var shape = new Shape(AdminListConstants.ActionsShapeType, new AdminListActionsViewModel
        {
            Layout = explicitLayout ? (AdminListActionsLayout)42 : null,
        });
        using var services = CreateServices(new AdminListOptions { DefaultActionsLayout = (AdminListActionsLayout)42 });

        await Assert.ThrowsAsync<InvalidOperationException>(() => DisplayingAsync(shape, services));
    }

    [Fact]
    public async Task DisplayingAsync_AdminListCell_AddsColumnAndListAlternates()
    {
        var shape = new Shape(AdminListConstants.CellShapeType, new AdminListCellViewModel
        {
            ListName = "Contents",
            Column = new AdminListColumn { Name = "Actions" },
        });

        await DisplayingAsync(shape);

        Assert.Equal(["AdminListCell__Actions", "AdminListCell__Contents__Actions"], shape.Alternates);
    }

    [Fact]
    public async Task DisplayingAsync_AdminListCellWithoutColumn_AddsNoAlternates()
    {
        var shape = new Shape(AdminListConstants.CellShapeType, new AdminListCellViewModel());

        await DisplayingAsync(shape);

        Assert.Empty(shape.Alternates);
    }

    [Fact]
    public async Task DisplayingAsync_SiteLetsUsersChoose_OffersTheOtherLayouts()
    {
        var shape = CreateList("Contents", AdminListLayout.Grid);

        using var services = CreateSelectorServices();
        await DisplayingAsync(shape, services);

        var selector = shape.GetModel<AdminListViewModel>().LayoutSelector;
        await DisplayingAsync(selector, services);

        var model = selector.GetModel<AdminListLayoutSelectorViewModel>();
        Assert.Equal("Contents", model.ListName);
        Assert.Equal(AdminListLayout.Grid, model.Current);
        Assert.Equal("/Admin/Contents?layout=List", model.ListUrl);
        Assert.Equal("/Admin/Contents?layout=Grid", model.GridUrl);
        Assert.True(model.ShowSelector);
    }

    [Fact]
    public async Task DisplayingAsync_PageTurnsTheSelectorOff_OffersNoLayout()
    {
        var shape = CreateList("Contents", AdminListLayout.Grid);
        shape.GetModel<AdminListViewModel>().ShowLayoutSelector = false;

        using var services = CreateSelectorServices();
        await DisplayingAsync(shape, services);

        Assert.Null(shape.GetModel<AdminListViewModel>().LayoutSelector);
    }

    private static Shape CreateList(string name, AdminListLayout? layout)
        => new(AdminListConstants.ShapeType, new AdminListViewModel(new AdminListContext()) { Name = name, Layout = layout });

    private static ServiceProvider CreateServices(AdminListOptions options)
        => new ServiceCollection()
            .AddSingleton(Mock.Of<IOptionsMonitor<AdminListOptions>>(monitor => monitor.CurrentValue == options))
            .BuildServiceProvider();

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
            .BuildServiceProvider();
    }

    private static async Task DisplayingAsync(Shape shape, IServiceProvider services = null)
    {
        var builder = new ShapeTableBuilder(Mock.Of<IFeatureInfo>(feature => feature.Id == "OrchardCore.Admin"));
        await new AdminListShapeTableProvider().DiscoverAsync(builder);

        var descriptor = new ShapeDescriptor { ShapeType = shape.Type };

        foreach (var alteration in builder.BuildAlterations().Where(alteration => alteration.ShapeType == shape.Type))
        {
            alteration.Alter(descriptor);
        }

        var context = new ShapeDisplayContext(shape, services);

        foreach (var displaying in descriptor.Displaying)
        {
            await displaying(context);
        }
    }
}
