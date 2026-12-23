using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Razor;
using OrchardCore.Templates.ViewModels;
using OrchardCore.Tests.Apis.Context;
using OrchardCore.Title.ViewModels;

namespace OrchardCore.Tests.DisplayManagement;

public class RazorShapeTemplateViewEngineTests
{
    [Fact]
    public async Task RenderAsync_CheckboxInTheFormOfAView_RendersItsHiddenFieldInTheShape()
    {
        using var context = new SiteContext();
        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var viewContext = CreateViewContext(scope.ServiceProvider);
            viewContext.FormContext = new FormContext { CanRenderAtEndOfForm = true };

            var html = await RenderAsync(scope.ServiceProvider, viewContext, new Shape("AllTemplatesDeploymentStep_Fields_Edit", new AllTemplatesDeploymentStepViewModel { ExportAsFiles = true })
            {
                Prefix = "Step",
            });

            using var document = new HtmlParser().ParseDocument(html);
            var fields = document.QuerySelectorAll("[name='Step.ExportAsFiles']");

            Assert.Equal(["checkbox", "hidden"], fields.Select(field => field.GetAttribute("type")));
            Assert.False(viewContext.FormContext.HasEndOfFormContent);
        });
    }

    [Fact]
    public async Task RenderAsync_SameTemplateSeveralTimes_UsesTheValuesOfEachShape()
    {
        using var context = new SiteContext();
        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var viewContext = CreateViewContext(scope.ServiceProvider);

            foreach (var name in new[] { "First", "Second", "Third" })
            {
                var title = await RenderAsync(scope.ServiceProvider, viewContext, new Shape("TitlePart", new TitlePartViewModel { Title = name }));
                Assert.Equal($"<h1>{name}</h1>", title.Trim());

                var step = await RenderAsync(scope.ServiceProvider, viewContext, new Shape("AllTemplatesDeploymentStep_Fields_Edit", new AllTemplatesDeploymentStepViewModel())
                {
                    Prefix = name,
                });
                Assert.Contains($"name=\"{name}.ExportAsFiles\"", step);
            }
        });
    }

    [Fact]
    public async Task RenderAsync_ViewDataOfTheView_IsReadButNotChangedByTheTemplate()
    {
        using var context = new SiteContext();
        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var viewContext = CreateViewContext(scope.ServiceProvider);
            viewContext.ViewData.Model = "View";

            await RenderAsync(scope.ServiceProvider, viewContext, new Shape("TitlePart", new TitlePartViewModel { Title = "Title" }) { Prefix = "Title" });

            Assert.Equal("View", viewContext.ViewData.Model);
            Assert.Equal(string.Empty, viewContext.ViewData.TemplateInfo.HtmlFieldPrefix);
        });
    }

    [Fact]
    public async Task ZoneHelpers_ViewThatIsNotAShapeTemplate_Throw()
    {
        var page = new TestPage { Path = "/Views/Admin/Index.cshtml" };

        Assert.Contains(page.Path, Assert.Throws<InvalidOperationException>(() => page.HasZone("Content")).Message);
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await page.DisplayZoneAsync("Content"));
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await page.DisplayItemsAsync());
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await page.DisplayChildContentAsync());
    }

    // Renders a shape as the view of the view context does.
    private static async Task<string> RenderAsync(IServiceProvider services, ViewContext viewContext, Shape shape)
    {
        var viewContextAccessor = services.GetRequiredService<ViewContextAccessor>();
        var previous = viewContextAccessor.ViewContext;
        viewContextAccessor.ViewContext = viewContext;

        try
        {
            using var writer = new StringWriter();
            await services.GetRequiredService<IShapeRenderer>().RenderAsync(shape, writer);

            Assert.Same(viewContext, viewContextAccessor.ViewContext);

            return writer.ToString();
        }
        finally
        {
            viewContextAccessor.ViewContext = previous;
        }
    }

    private static ViewContext CreateViewContext(IServiceProvider services)
    {
        var httpContext = SiteContext.HttpContextAccessor.HttpContext;

        return new ViewContext(
            new ActionContext(httpContext, new RouteData(), new ActionDescriptor()),
            Mock.Of<IView>(),
            new ViewDataDictionary(services.GetRequiredService<IModelMetadataProvider>(), new ModelStateDictionary()),
            new TempDataDictionary(httpContext, services.GetRequiredService<ITempDataProvider>()),
            TextWriter.Null,
            new HtmlHelperOptions());
    }

    private sealed class TestPage : RazorPage<object>
    {
        public override Task ExecuteAsync() => Task.CompletedTask;
    }
}
