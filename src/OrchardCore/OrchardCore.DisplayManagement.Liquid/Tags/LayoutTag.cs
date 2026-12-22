using System.Text.Encodings.Web;
using Fluid;
using Fluid.Ast;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.DisplayManagement.Razor;
using OrchardCore.Liquid;

namespace OrchardCore.DisplayManagement.Liquid.Tags;

public class LayoutTag
{
    public static async ValueTask<Completion> WriteToAsync(Expression expression, IFluidOutput _1, TextEncoder _2, TemplateContext context)
    {
        var services = ((LiquidTemplateContext)context).Services;

        var viewContextAccessor = services.GetRequiredService<ViewContextAccessor>();
        var viewContext = viewContextAccessor.ViewContext;

        if (viewContext.HttpContext?.Features.Get<RazorViewFeature>()?.ThemeLayout is { } layout)
        {
            var value = (await expression.EvaluateAsync(context)).ToStringValue(context);

            layout.Alternates = layout.Alternates.Remove(value).Add(value);
        }

        return Completion.Normal;
    }
}
