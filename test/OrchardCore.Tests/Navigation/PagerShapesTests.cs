using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using OrchardCore.DisplayManagement;
using OrchardCore.Navigation;
using OrchardCore.Tests.Stubs;

namespace OrchardCore.Tests.Navigation;

public class PagerShapesTests
{
    [Fact]
    public void Pager_PageSizeSelector_IsProvidedAsShape_WithoutThemeTemplate()
    {
        // Themes that don't provide a "Pager_PageSizeSelector" template rely on this default implementation.
        var method = typeof(PagerShapes).GetMethod(nameof(PagerShapes.Pager_PageSizeSelector));

        Assert.NotNull(method);
        Assert.NotNull(method.GetCustomAttributes(typeof(ShapeAttribute), false).SingleOrDefault());
    }

    [Fact]
    public async Task Pager_PageSizeSelector_WithItems_RendersSelectWithSelectedOption()
    {
        var html = await RenderPageSizeSelectorAsync(
        [
            new SelectListItem { Text = "10", Value = "/blog?pageSize=10" },
            new SelectListItem { Text = "25", Value = "/blog?q=a&pageSize=25", Selected = true },
        ]);

        Assert.Contains("<div class=\"pager-page-size\"><label>Items per page</label><select", html);
        Assert.Contains("aria-label=\"Items per page\"", html);
        Assert.Contains("<option value=\"/blog?pageSize=10\">10</option>", html);
        Assert.Contains("<option selected=\"selected\" value=\"/blog?q=a&amp;pageSize=25\">25</option>", html);
    }

    [Fact]
    public async Task Pager_PageSizeSelector_WithoutItems_RendersNothing()
    {
        Assert.Empty(await RenderPageSizeSelectorAsync(null));
        Assert.Empty(await RenderPageSizeSelectorAsync([]));
    }

    [Fact]
    public async Task ActionLink_Disabled_RendersWithoutHrefAndRel()
    {
        var shape = new Shape("ActionLink", new ActionLinkViewModel { Value = "Previous", Disabled = true });
        shape.Attributes["rel"] = "prev";

        Assert.Equal("<a>Previous</a>", await RenderActionLinkAsync(shape));
    }

    [Fact]
    public async Task ActionLink_Enabled_KeepsRel()
    {
        var shape = new Shape("ActionLink", new ActionLinkViewModel { Value = "Next" });
        shape.Attributes["rel"] = "next";

        var html = await RenderActionLinkAsync(shape);

        Assert.Contains("href=\"/blog?pagenum=2\"", html);
        Assert.Contains("rel=\"next\"", html);
    }

    private static async Task<string> RenderPageSizeSelectorAsync(IList<SelectListItem> pageSizes)
    {
        using var renderer = new TestShapeRenderer();
        renderer.AddTemplate("Pager_PageSizeSelector", CreatePagerShapes().Pager_PageSizeSelector);

        return await renderer.RenderAsync(new Shape("Pager_PageSizeSelector", new PageSizeSelectorViewModel { PageSizes = pageSizes }));
    }

    private static async Task<string> RenderActionLinkAsync(Shape shape)
    {
        var url = new Mock<IUrlHelper>();
        url.Setup(u => u.Action(It.IsAny<UrlActionContext>())).Returns("/blog?pagenum=2");

        using var services = new ServiceCollection()
            .AddSingleton(new ViewContextAccessor { ViewContext = new ViewContext() })
            .AddSingleton(Mock.Of<IUrlHelperFactory>(factory => factory.GetUrlHelper(It.IsAny<ActionContext>()) == url.Object))
            .BuildServiceProvider();

        using var renderer = new TestShapeRenderer { Services = services };
        renderer.AddTemplate("ActionLink", PagerShapes.ActionLink);

        return await renderer.RenderAsync(shape);
    }

    private static PagerShapes CreatePagerShapes()
    {
        var localizer = new Mock<IStringLocalizer<PagerShapes>>();
        localizer.Setup(l => l[It.IsAny<string>()])
            .Returns<string>(name => new LocalizedString(name, name));

        return new PagerShapes(localizer.Object);
    }
}
