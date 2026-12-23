using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.Liquid;
using OrchardCore.Templates.Models;

namespace OrchardCore.Templates.Services;

/// <summary>
/// Creates the shape templates of the Liquid templates of a document.
/// </summary>
internal static class DocumentShapeTemplates
{
    // The document is a cached instance that is replaced when a template changes, and so are its shape templates.
    private static readonly ConditionalWeakTable<TemplatesDocument, ShapeTemplates> s_templates = [];

    /// <param name="document">The templates, which are cached with the document.</param>
    /// <param name="preview">The templates that are only used in the current request, or <see langword="null"/>.</param>
    /// <param name="source">The name of the templates in the diagnostics.</param>
    public static ShapeTemplates Get(TemplatesDocument document, TemplatesDocument preview, string source)
    {
        if (preview?.Templates is not { Count: > 0 })
        {
            return s_templates.GetValue(document, document => new ShapeTemplates(CreateBindings(document, source)));
        }

        var bindings = CreateBindings(document, source);

        foreach (var (name, template) in preview.Templates)
        {
            bindings[name] = CreateBinding(name, template, source);
        }

        return new ShapeTemplates(bindings);
    }

    private static Dictionary<string, ShapeBinding> CreateBindings(TemplatesDocument document, string source)
        => document.Templates.ToDictionary(x => x.Key, x => CreateBinding(x.Key, x.Value, source), StringComparer.OrdinalIgnoreCase);

    private static ShapeBinding CreateBinding(string name, Template template, string source)
    {
        var content = template.Content;

        return new ShapeBinding
        {
            BindingName = name,
            BindingSource = $"{source}/{name}.liquid",
            RenderAsync = async context =>
            {
                await context.CaptureChildContentAsync();

                await context.Services.GetRequiredService<ILiquidTemplateManager>()
                    .RenderAsync(content, context.Output, context.HtmlEncoder, context.Shape, properties: null);
            },
        };
    }
}
