using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Razor;
using OrchardCore.DisplayManagement.Theming;
using OrchardCore.Tests.Stubs;

namespace OrchardCore.Tests.DisplayManagement;

public class ErrorRenderingTests
{
    [Theory]
    [InlineData("Content")]
    [InlineData("LaterZone")]
    [InlineData("Layout")]
    [InlineData("AfterLayout")]
    public async Task ExecuteAsync_RenderingFails_ResetsLayoutForRetry(string failurePoint)
    {
        var renderingFailure = new InvalidOperationException("Layout rendering failed.");
        var failed = false;

        using var renderer = new TestShapeRenderer()
            .AddTemplate("Zone", context => context.RenderItemsAsync())
            .AddTemplate("Fail", _ => throw renderingFailure)
            .AddTemplate("Layout", async context =>
            {
                FailOnce("Layout");

                foreach (var zone in context.Shape.Zones)
                {
                    await context.RenderAsync(zone);
                }

                FailOnce("AfterLayout");
            });

        await using var services = new ServiceCollection()
            .AddSingleton<IShapeRenderer>(renderer.Renderer)
            .AddScoped<ViewContextAccessor>()
            .AddLogging()
            .AddMvcCore()
            .AddViews()
            .Services
            .BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        var layout = new Shape("Layout");
        context.Features.Set(new RazorViewFeature { ThemeLayout = layout });
        layout.GetOrAddZone("Footer").Add(new HtmlString("widget"));

        if (failurePoint is "Content" or "LaterZone")
        {
            layout.GetOrAddZone(failurePoint).Add(new Shape("Fail"));
        }

        using var writer = new StringWriter();
        var page = new ThemeLayout
        {
            ViewContext = new ViewContext
            {
                HttpContext = context,
                View = Mock.Of<IView>(),
                Writer = writer,
            },
            BodyContent = new HtmlString("Original body"),
            HtmlEncoder = HtmlEncoder.Default,
        };

        Assert.Same(renderingFailure, await Assert.ThrowsAsync<InvalidOperationException>(page.ExecuteAsync));
        Assert.Same(layout, page.ThemeLayout);
        Assert.Empty(layout.Zones);

        // The error page is written after the output of the failed page is discarded.
        writer.GetStringBuilder().Clear();
        layout.GetOrAddZone("Footer").Add(new HtmlString("widget"));
        page.BodyContent = new HtmlString("Error body");
        await page.ExecuteAsync();

        // The zones are written in the order they were created.
        Assert.Equal("widgetError body", writer.ToString());

        void FailOnce(string point)
        {
            if (!failed && failurePoint == point)
            {
                failed = true;

                throw renderingFailure;
            }
        }
    }
}
