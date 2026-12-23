using System.Text.Encodings.Web;
using Fluid;
using Fluid.Ast;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.DisplayManagement.Layout;
using OrchardCore.Liquid;

namespace OrchardCore.DisplayManagement.Liquid.Tags;

public class RenderSectionTag
{
    public static async ValueTask<Completion> WriteToAsync(IReadOnlyList<FilterArgument> argumentsList, IFluidOutput output, TextEncoder _, TemplateContext context)
    {
        var services = ((LiquidTemplateContext)context).Services;

        var layout = services.GetRequiredService<ILayoutAccessor>().Layout;
        var shapeRenderer = services.GetRequiredService<IShapeRenderer>();

        var arguments = new NamedExpressionList(argumentsList);

        var nameExpression = arguments["name", 0] ?? throw new ArgumentException("render_section tag requires a name argument");
        var name = (await nameExpression.EvaluateAsync(context)).ToStringValue(context);

        var requiredExpression = arguments["required", 1];
        var required = requiredExpression != null && (await requiredExpression.EvaluateAsync(context)).ToBooleanValue(context);

        if (required && !layout.HasZone(name))
        {
            throw new InvalidOperationException("Zone not found while invoking 'render_section': " + name);
        }

        await shapeRenderer.RenderAsync(layout.GetZone(name), output.AsTextWriter());

        return Completion.Normal;
    }
}
