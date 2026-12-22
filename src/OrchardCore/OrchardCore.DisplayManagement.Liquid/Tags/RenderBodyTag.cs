using System.Text.Encodings.Web;
using Fluid;
using Fluid.Ast;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.DisplayManagement.Layout;
using OrchardCore.Liquid;

namespace OrchardCore.DisplayManagement.Liquid.Tags;

public class RenderBodyTag
{
    public static async ValueTask<Completion> WriteToAsync(IFluidOutput output, TextEncoder _, TemplateContext context)
    {
        var services = ((LiquidTemplateContext)context).Services;

        var layout = services.GetRequiredService<ILayoutAccessor>().Layout;
        var shapeRenderer = services.GetRequiredService<IShapeRenderer>();

        await shapeRenderer.RenderAsync(layout.GetZone("Content"), output.AsTextWriter());

        return Completion.Normal;
    }
}
