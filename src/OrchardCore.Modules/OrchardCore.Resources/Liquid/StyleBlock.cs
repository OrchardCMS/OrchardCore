using System.Net.Mime;
using System.Text.Encodings.Web;
using Fluid;
using Fluid.Ast;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.DisplayManagement.Html;
using OrchardCore.DisplayManagement.Liquid;
using OrchardCore.Liquid;
using OrchardCore.ResourceManagement;

namespace OrchardCore.Resources.Liquid;

public class StyleBlock
{
    private static readonly char[] s_separators = [',', ' '];

    public static async ValueTask<Completion> WriteToAsync(IReadOnlyList<FilterArgument> argumentsList, IReadOnlyList<Statement> statements, IFluidOutput output, TextEncoder encoder, TemplateContext context)
    {
        var services = ((LiquidTemplateContext)context).Services;
        var resourceManager = services.GetRequiredService<IResourceManager>();

        string name = null;
        string condition = null;
        string culture = null;
        bool? debug = null;
        string dependsOn = null;
        string version = null;
        var at = ResourceLocation.Unspecified;

        Dictionary<string, string> customAttributes = null;

        foreach (var argument in argumentsList)
        {
            switch (argument.Name)
            {
                case "name": name = (await argument.Expression.EvaluateAsync(context)).ToStringValue(context); break;
                case "condition": condition = (await argument.Expression.EvaluateAsync(context)).ToStringValue(context); break;
                case "culture": culture = (await argument.Expression.EvaluateAsync(context)).ToStringValue(context); break;
                case "debug": debug = (await argument.Expression.EvaluateAsync(context)).ToBooleanValue(context); break;
                case "depends_on": dependsOn = (await argument.Expression.EvaluateAsync(context)).ToStringValue(context); break;
                case "version": version = (await argument.Expression.EvaluateAsync(context)).ToStringValue(context); break;
                case "at": Enum.TryParse((await argument.Expression.EvaluateAsync(context)).ToStringValue(context), ignoreCase: true, out at); break;
                default: (customAttributes ??= [])[argument.Name] = (await argument.Expression.EvaluateAsync(context)).ToStringValue(context); break;
            }
        }

        if (!string.IsNullOrEmpty(name))
        {
            // Resource required

            var setting = resourceManager.RegisterResource("stylesheet", name);

            if (customAttributes != null)
            {
                foreach (var attribute in customAttributes)
                {
                    setting.SetAttribute(attribute.Key, attribute.Value);
                }
            }

            if (at != ResourceLocation.Unspecified)
            {
                setting.AtLocation(at);
            }
            else
            {
                setting.AtLocation(ResourceLocation.Head);
            }

            if (!string.IsNullOrEmpty(condition))
            {
                setting.UseCondition(condition);
            }

            if (debug != null)
            {
                setting.UseDebugMode(debug.Value);
            }

            if (!string.IsNullOrEmpty(culture))
            {
                setting.UseCulture(culture);
            }

            if (!string.IsNullOrEmpty(version))
            {
                setting.UseVersion(version);
            }

            // This allows additions to the pre registered style dependencies.
            if (!string.IsNullOrEmpty(dependsOn))
            {
                setting.SetDependencies(dependsOn.Split(s_separators, StringSplitOptions.RemoveEmptyEntries));
            }

            var content = "";

            if (statements != null && statements.Count > 0)
            {
                using var sw = new ViewBufferTextWriterContent();
                var completion = await statements.RenderStatementsAsync(sw, encoder, context);

                if (completion != Completion.Normal)
                {
                    return completion;
                }

                content = sw.ToString();
            }

            if (!string.IsNullOrWhiteSpace(content))
            {
                // Inline named style definition
                resourceManager.InlineManifest.DefineStyle(name).SetInnerContent(content);
            }

            if (at == ResourceLocation.Inline)
            {
                resourceManager.RenderLocalStyle(setting, output.AsTextWriter());
            }
        }
        else
        {
            // Custom style content

            var content = "";

            if (statements != null && statements.Count > 0)
            {
                using var sw = new ViewBufferTextWriterContent();
                var completion = await statements.RenderStatementsAsync(sw, encoder, context);

                if (completion != Completion.Normal)
                {
                    return completion;
                }

                content = sw.ToString();
            }

            var builder = new TagBuilder("style");
            builder.InnerHtml.AppendHtml(content);
            builder.TagRenderMode = TagRenderMode.Normal;

            if (customAttributes != null)
            {
                foreach (var attribute in customAttributes)
                {
                    builder.Attributes.Add(attribute.Key, attribute.Value);
                }
            }

            // If no type was specified, define a default one
            if (!builder.Attributes.ContainsKey("type"))
            {
                builder.Attributes.Add("type", MediaTypeNames.Text.Css);
            }

            if (at == ResourceLocation.Inline)
            {
                output.Write(builder, (HtmlEncoder)encoder);
            }
            else
            {
                resourceManager.RegisterStyle(builder);
            }
        }

        return Completion.Normal;
    }
}
