using Fluid;
using Fluid.Ast;
using Fluid.Values;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Html;
using OrchardCore.DisplayManagement.Liquid;
using OrchardCore.DisplayManagement.Liquid.Tags;
using OrchardCore.DisplayManagement.Razor;
using OrchardCore.Liquid;

namespace OrchardCore.Tests.DisplayManagement;

public class LayoutTagTests
{
    [Fact]
    public async Task WriteToAsync_ShapeTemplateWithoutRazorPage_AddsAlternateToThemeLayout()
    {
        // Arrange. Liquid shape templates are rendered without a Razor page.
        var layout = new Shape("Layout");

        var httpContext = new DefaultHttpContext();
        httpContext.Features.Set(new RazorViewFeature { ThemeLayout = layout });

        var services = new ServiceCollection()
            .AddSingleton(new ViewContextAccessor { ViewContext = new ViewContext { HttpContext = httpContext, View = Mock.Of<IView>() } })
            .BuildServiceProvider();

        var context = new LiquidTemplateContext(services, TemplateOptions.Default);

        // Act
        await LayoutTag.WriteToAsync(new LiteralExpression(StringValue.Create("Layout__Landing")), new ViewBufferTextWriterContent(), NullEncoder.Default, context);
        await LayoutTag.WriteToAsync(new LiteralExpression(StringValue.Create("Layout__Landing")), new ViewBufferTextWriterContent(), NullEncoder.Default, context);

        // Assert
        Assert.Equal(["Layout__Landing"], layout.Alternates);
    }
}
