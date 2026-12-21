using Microsoft.Extensions.Options;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Handlers;
using OrchardCore.Dashboards.Handlers;
using OrchardCore.Dashboards.Models;
using static OrchardCore.Tests.Modules.OrchardCore.Dashboards.DashboardTestHelper;

namespace OrchardCore.Tests.Modules.OrchardCore.Dashboards;

public class DashboardPartHandlerTests
{
    [Fact]
    public async Task ImportingAsync_WidgetWithoutDashboard_AssignsDefaultType()
    {
        var handler = CreateHandler();
        var widget = CreateWidget(dashboardType: null, ownerId: null);
        var part = widget.GetOrCreate<DashboardPart>();

        await handler.ImportingAsync(new ImportContentContext(widget), part);

        Assert.Equal(SiteType, widget.GetOrCreate<DashboardPart>().DashboardType);
    }

    [Fact]
    public async Task ImportingAsync_DashboardTypeInAnotherCasing_UsesRegisteredName()
    {
        var handler = CreateHandler();
        var widget = CreateWidget(SiteType.ToLowerInvariant(), ownerId: null);
        var part = widget.GetOrCreate<DashboardPart>();

        await handler.ImportingAsync(new ImportContentContext(widget), part);

        Assert.Equal(SiteType, widget.GetOrCreate<DashboardPart>().DashboardType);
    }

    [Fact]
    public async Task CreatingAsync_WidgetWithDashboard_KeepsItsType()
    {
        var handler = CreateHandler();
        var widget = CreateWidget(UserType, "user1");
        var part = widget.GetOrCreate<DashboardPart>();

        await handler.CreatingAsync(new CreateContentContext(widget), part);

        Assert.Equal(UserType, widget.GetOrCreate<DashboardPart>().DashboardType);
    }

    [Fact]
    public async Task ImportingAsync_WidgetWithoutTitle_TakesDisplayText()
    {
        var handler = CreateHandler();
        var widget = CreateWidget(SiteType, ownerId: null);
        widget.DisplayText = "Recent content";
        var part = widget.GetOrCreate<DashboardPart>();

        await handler.ImportingAsync(new ImportContentContext(widget), part);

        var result = widget.GetOrCreate<DashboardPart>();
        Assert.Equal("Recent content", result.Title);
        Assert.True(result.ShowTitle);
    }

    [Fact]
    public async Task UpdatingAsync_TypeWithoutTitlePart_SetsDisplayTextToTitle()
    {
        var handler = CreateHandler();
        var widget = CreateWidget(SiteType, ownerId: null);
        widget.DisplayText = "Old title";
        var part = widget.GetOrCreate<DashboardPart>();
        part.Title = "New title";

        await handler.UpdatingAsync(new UpdateContentContext(widget), part);

        Assert.Equal("New title", widget.DisplayText);
    }

    [Fact]
    public async Task UpdatingAsync_TypeWithTitlePart_KeepsDisplayText()
    {
        var handler = CreateHandler();
        var widget = CreateWidget(SiteType, ownerId: null);
        widget.ContentType = TitledWidgetType;
        widget.DisplayText = "Item title";
        var part = widget.GetOrCreate<DashboardPart>();
        part.Title = "Widget title";

        await handler.UpdatingAsync(new UpdateContentContext(widget), part);

        Assert.Equal("Item title", widget.DisplayText);
        Assert.Equal("Widget title", widget.GetOrCreate<DashboardPart>().Title);
    }

    private static DashboardPartHandler CreateHandler()
        => new(CreateContentDefinitionManager(), Options.Create(CreateOptions()));
}
