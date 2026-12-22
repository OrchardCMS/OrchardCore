using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Options;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Implementation;
using OrchardCore.DisplayManagement.Theming;

namespace OrchardCore.Tests.Stubs;

/// <summary>
/// Renders shapes with the templates that a test declares.
/// </summary>
public sealed class TestShapeRenderer : IDisposable
{
    private readonly Dictionary<string, ShapeDescriptor> _descriptors = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ShapeBinding> _bindings = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<IShapeRenderFilter> _filters = [];
    private readonly List<IShapeTemplateSource> _sources = [];

    private ShapeRenderer _renderer;

    public ShapeRenderingOptions Options { get; } = new();

    /// <summary>
    /// The services the templates and the handlers can use.
    /// </summary>
    public IServiceProvider Services { get; init; } = Mock.Of<IServiceProvider>();

    public HtmlEncoder HtmlEncoder { get; init; } = HtmlEncoder.Default;

    /// <summary>
    /// The renderer, which can't be configured anymore once it is used.
    /// </summary>
    public ShapeRenderer Renderer => _renderer ??= new ShapeRenderer(
        _filters,
        _sources,
        new TestShapeTableManager(new ShapeTable(_descriptors, _bindings)),
        new MockThemeManager(null),
        Mock.Of<IOptionsMonitor<ShapeRenderingOptions>>(monitor => monitor.CurrentValue == Options),
        HtmlEncoder,
        Services);

    /// <summary>
    /// Returns the descriptor of a shape type, to add handlers or wrappers.
    /// </summary>
    public ShapeDescriptor Describe(string shapeType)
    {
        if (!_descriptors.TryGetValue(shapeType, out var descriptor))
        {
            _descriptors[shapeType] = descriptor = new ShapeDescriptor { ShapeType = shapeType };
        }

        return descriptor;
    }

    public TestShapeRenderer AddTemplate(string name, string html, string source = null)
        => AddTemplate(name, context => Write(context, html), source);

    public TestShapeRenderer AddTemplate(string name, Func<ShapeRenderContext, ValueTask> template, string source = null)
    {
        _bindings[name] = CreateBinding(name, template, source);

        return this;
    }

    public TestShapeRenderer AddTemplateSource(params (string Name, string Html)[] templates)
    {
        _sources.Add(new TemplateSource(new ShapeTemplates(templates.ToDictionary(
            template => template.Name,
            template => CreateBinding(template.Name, context => Write(context, template.Html), $"Templates/{template.Name}.liquid"),
            StringComparer.OrdinalIgnoreCase))));

        return this;
    }

    public TestShapeRenderer AddFilter(IShapeRenderFilter filter)
    {
        _filters.Add(filter);

        return this;
    }

    /// <summary>
    /// Renders a shape directly to an output, as a page does.
    /// </summary>
    public async Task<string> RenderAsync(Shape shape)
    {
        using var writer = new StringWriter();
        await Renderer.RenderAsync(shape, writer);

        return writer.ToString();
    }

    public void Dispose() => _renderer?.Dispose();

    private static ValueTask Write(ShapeRenderContext context, string html)
    {
        context.Write(new HtmlString(html));

        return ValueTask.CompletedTask;
    }

    private static ShapeBinding CreateBinding(string name, Func<ShapeRenderContext, ValueTask> template, string source) => new()
    {
        BindingName = name,
        BindingSource = source,
        RenderAsync = template,
    };

    private sealed class TemplateSource : IShapeTemplateSource
    {
        private readonly ShapeTemplates _templates;

        public TemplateSource(ShapeTemplates templates)
        {
            _templates = templates;
        }

        public ValueTask<ShapeTemplates> GetTemplatesAsync() => ValueTask.FromResult(_templates);
    }
}
