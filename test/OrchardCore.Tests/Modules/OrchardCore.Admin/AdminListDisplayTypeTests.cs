using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using OrchardCore.Admin;
using OrchardCore.Admin.Models;
using OrchardCore.Admin.Services;
using OrchardCore.Admin.TagHelpers;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Tests.Apis.Context;

namespace OrchardCore.Tests.Modules.OrchardCore.Admin;

public class AdminListDisplayTypeTests
{
    [Theory]
    [InlineData("SummaryAdmin", "Content")]
    [InlineData("SummaryAdminGrid", "Name")]
    public async Task ApplyAsync_SharedShape_UsesDisplaySpecificZone(string displayType, string expectedZone)
    {
        var row = new Shape("Test");
        var child = new Shape("Test");
        var context = new BuildDisplayContext(row, displayType, "", null, null);

        await new ShapeResult("Name", _ => ValueTask.FromResult(child))
            .Location("SummaryAdmin", "Content:10")
            .Location("SummaryAdminGrid", "Name:20")
            .ApplyAsync(context);

        Assert.Same(child, Assert.Single(row.GetZone(expectedZone).Items));
        Assert.Equal(displayType, child.DisplayType);
        Assert.False(child.Column.HasValue);
        Assert.False(row.HasZone(expectedZone == "Name" ? "Content" : "Name"));
    }

    [Theory]
    [InlineData("SummaryAdmin", false)]
    [InlineData("SummaryAdminGrid", true)]
    public async Task ApplyAsync_GridOnlyShape_IsNotBuiltForList(string displayType, bool expected)
    {
        var row = new Shape("Test");
        var builds = 0;
        var context = new BuildDisplayContext(row, displayType, "", null, null);

        await new ShapeResult("Statistics", _ =>
            {
                builds++;
                return ValueTask.FromResult(new Shape("Test"));
            })
            .Location("SummaryAdminGrid", "Statistics:1")
            .ApplyAsync(context);

        Assert.Equal(expected ? 1 : 0, builds);
        Assert.Equal(expected, row.HasZone("Statistics"));
    }

    [Theory]
    [InlineData("Culture:10", "Culture")]
    [InlineData("-", null)]
    public async Task DisplayAsync_GridPlacement_MovesOrHidesShapeWithoutCellCopies(string location, string column)
    {
        using var site = new SiteContext();
        await site.InitializeAsync();

        await site.UsingTenantScopeAsync(async scope =>
        {
            Shape child = null;
            Shape row = null;
            var builds = 0;
            var manager = new Mock<IAdminListItemDisplayManager<string>>();
            manager.Setup(value => value.BuildDisplayAsync("item", It.IsAny<IUpdateModel>(), It.IsAny<string>()))
                .Returns(async (string _, IUpdateModel _, string displayType) =>
                {
                    builds++;
                    Assert.Equal("SummaryAdminGrid", displayType);
                    row = new Shape("Test_SummaryAdminGrid");
                    var context = new BuildDisplayContext(row, displayType, "", null, null)
                    {
                        FindPlacement = (_, _, type, _) => type == "SummaryAdminGrid" ? new PlacementInfo(location) : null,
                    };
                    await new ShapeResult("AdminListTestCell", _ =>
                        {
                            child = Shape.FromHtml(new HtmlString("<span data-test-cell=\"moved\">Moved action</span>"));
                            return ValueTask.FromResult(child);
                        })
                        .Location("SummaryAdmin", "Actions:10")
                        .Location("SummaryAdminGrid", "Actions:10")
                        .ApplyAsync(context);

                    return row;
                });

            using var services = new ServiceCollection()
                .AddSingleton(manager.Object)
                .AddSingleton(Mock.Of<IUpdateModelAccessor>())
                .BuildServiceProvider();
            var builder = new AdminListBuilder(
                scope.ServiceProvider.GetRequiredService<AdminListLayoutResolver>(),
                scope.ServiceProvider.GetRequiredService<IAdminListColumnsBuilder>(),
                scope.ServiceProvider.GetRequiredService<IOptionsMonitor<AdminListOptions>>(),
                NullLogger<AdminListBuilder>.Instance,
                new AdminListRowBuilder(services));
            var renderer = scope.ServiceProvider.GetRequiredService<IShapeRenderer>();
            var display = new Mock<IShapeRenderer>();
            display.Setup(value => value.CaptureAsync(It.IsAny<Shape>())).Returns(async (Shape shape) =>
            {
                Assert.Equal(0, builds);
                await builder.BuildAsync(shape.GetModel<AdminListViewModel>(), TestContext.Current.CancellationToken);
                return await renderer.CaptureAsync(shape);
            });
            var tag = new AdminListTagHelper(display.Object)
            {
                Name = "PlacementTest",
                Context = new AdminListContext<string>
                {
                    Source = ["item"],
                    Columns =
                    [
                        new() { Name = "Culture" },
                        AdminListColumns.Actions(new("Actions", "Actions")),
                    ],
                    Layout = AdminListLayout.Grid,
                    ShowLayoutSelector = false,
                    ShowToolbar = false,
                },
            };
            var tagContext = new TagHelperContext("admin-list", [], new Dictionary<object, object>(), "placement");
            var output = new TagHelperOutput("admin-list", [],
                (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));
            Assert.Equal(0, builds);
            await tag.ProcessAsync(tagContext, output);
            using var document = new HtmlParser().ParseDocument(output.Content.GetContent());

            Assert.Equal(1, builds);
            Assert.Empty(document.QuerySelectorAll(".admin-list-column-actions [data-test-cell='moved']"));
            Assert.Empty(document.QuerySelectorAll(".column-container, .column"));
            if (column != null)
            {
                Assert.Single(document.QuerySelectorAll(".admin-list-column-culture [data-test-cell='moved']"));
                Assert.Same(child, Assert.Single(row.GetZone(column).Items));
            }
            else
            {
                Assert.Null(child);
                Assert.Empty(document.QuerySelectorAll("[data-test-cell='moved']"));
            }
        });
    }
}
