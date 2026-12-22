using System.Text.Encodings.Web;
using Fluid;
using Fluid.Ast;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrchardCore.DisplayManagement.Html;
using OrchardCore.DisplayManagement.Layout;
using OrchardCore.DisplayManagement.Shapes;
using OrchardCore.Liquid;

namespace OrchardCore.DisplayManagement.Liquid.Tags;

public class ZoneTag
{
    public static async ValueTask<Completion> WriteToAsync(
        IReadOnlyList<FilterArgument> argumentsList,
        IReadOnlyList<Statement> statements,
        IFluidOutput _,
        TextEncoder encoder,
        TemplateContext context)
    {
        var services = ((LiquidTemplateContext)context).Services;
        var layoutAccessor = services.GetRequiredService<ILayoutAccessor>();
        var logger = services.GetRequiredService<ILogger<ZoneTag>>();

        string position = null;
        string name = null;

        for (var i = 0; i < argumentsList.Count; i++)
        {
            var argument = argumentsList[i];
            // check common case
            if (string.IsNullOrEmpty(argument.Name) && argument.Expression is LiteralExpression literalExpression)
            {
                name = literalExpression.Value.ToStringValue(context);
                continue;
            }

            switch (argument.Name)
            {
                case "position":
                    position = (await argument.Expression.EvaluateAsync(context)).ToStringValue(context);
                    break;

                case null:
                case "name":
                case "":
                    name ??= (await argument.Expression.EvaluateAsync(context)).ToStringValue(context);
                    break;
            }
        }

        if (statements != null && statements.Count > 0)
        {
            var content = new ViewBufferTextWriterContent();

            var completion = await statements.RenderStatementsAsync(content, encoder, context);

            if (completion != Completion.Normal)
            {
                return completion;
            }

            var zone = layoutAccessor.Layout.GetOrAddZone(name);

            if (zone.Content is null)
            {
                zone.Add(content, position);
            }
            else
            {
                logger.LogWarning("The content of a '{{% zone %}}' Liquid tag is ignored because the zone '{ZoneName}' is already rendered.", name);
            }
        }

        return Completion.Normal;
    }
}
