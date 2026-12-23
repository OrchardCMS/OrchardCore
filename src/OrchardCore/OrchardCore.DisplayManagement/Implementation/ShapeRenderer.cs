using System.Diagnostics;
using System.Net;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Html;
using OrchardCore.DisplayManagement.Theming;
using OrchardCore.Telemetry;

namespace OrchardCore.DisplayManagement.Implementation;

/// <summary>
/// Renders shapes with the templates of the current theme.
/// </summary>
/// <remarks>
/// The rendering of a shape only awaits what is asynchronous in its template and its handlers, and writes directly to
/// the output, so that a shape costs little more than what its template does.
/// </remarks>
public sealed class ShapeRenderer : IShapeRenderer, IDisposable
{
    private readonly IShapeRenderFilter[] _filters;
    private readonly IEnumerable<IShapeTemplateSource> _templateSources;
    private readonly IShapeTableManager _shapeTableManager;
    private readonly IThemeManager _themeManager;
    private readonly bool _writeDebugInformation;

    // Set when the first shape is rendered, as finding the theme and the templates is asynchronous.
    private ShapeTable _shapeTable;
    private ShapeBindings _bindings;
    private TimeSpan? _slowShapeThreshold;

    // The outputs can keep a reference to the buffers, so they are only released with the scope.
    private List<ViewBufferTextWriterContent> _buffers;

    public ShapeRenderer(
        IEnumerable<IShapeRenderFilter> filters,
        IEnumerable<IShapeTemplateSource> templateSources,
        IShapeTableManager shapeTableManager,
        IThemeManager themeManager,
        IOptionsMonitor<ShapeRenderingOptions> options,
        HtmlEncoder htmlEncoder,
        IServiceProvider services)
    {
        _filters = filters as IShapeRenderFilter[] ?? filters.ToArray();
        _templateSources = templateSources;
        _shapeTableManager = shapeTableManager;
        _themeManager = themeManager;
        _writeDebugInformation = options.CurrentValue.WriteShapeDebugInformation;
        HtmlEncoder = htmlEncoder;
        Services = services;
    }

    internal IServiceProvider Services { get; }

    internal HtmlEncoder HtmlEncoder { get; }

    /// <inheritdoc />
    public ValueTask RenderAsync(Shape shape, TextWriter output)
    {
        if (shape is null)
        {
            return ValueTask.CompletedTask;
        }

        if (shape.Content is { } content)
        {
            output.WriteHtml(content, HtmlEncoder);

            return ValueTask.CompletedTask;
        }

        if (_bindings is null)
        {
            return InitializeAndRenderAsync(shape, output);
        }

        if (_writeDebugInformation || DisplayManagementDiagnostics.IsEnabled || ShapeTelemetry.IsEnabled)
        {
            return RenderWithDiagnosticsAsync(shape, output);
        }

        return RenderFilterAsync(shape, output, 0);
    }

    /// <inheritdoc />
    public async ValueTask<IHtmlContent> CaptureAsync(Shape shape)
    {
        if (shape is null)
        {
            return HtmlString.Empty;
        }

        if (shape.Content is { } content)
        {
            return content;
        }

        var writer = CreateBuffer();

        await RenderAsync(shape, writer);

        return writer;
    }

    /// <summary>
    /// Releases the captured contents.
    /// </summary>
    public void Dispose()
    {
        if (_buffers is not null)
        {
            foreach (var buffer in _buffers)
            {
                buffer.Dispose();
            }

            _buffers = null;
        }
    }

    private ViewBufferTextWriterContent CreateBuffer()
    {
        var buffer = new ViewBufferTextWriterContent(releaseOnWrite: false);

        (_buffers ??= []).Add(buffer);

        return buffer;
    }

    internal ValueTask RenderItemsAsync(Shape shape, TextWriter output)
    {
        var items = shape.Items;

        for (var i = 0; i < items.Count; i++)
        {
            var task = RenderAsync(items[i], output);

            if (!task.IsCompletedSuccessfully)
            {
                return AwaitedAsync(this, task, items, i + 1, output);
            }
        }

        return ValueTask.CompletedTask;

        static async ValueTask AwaitedAsync(ShapeRenderer renderer, ValueTask task, IReadOnlyList<Shape> items, int index, TextWriter output)
        {
            await task;

            for (; index < items.Count; index++)
            {
                await renderer.RenderAsync(items[index], output);
            }
        }
    }

    internal ValueTask RenderFilterAsync(Shape shape, TextWriter output, int index)
    {
        if (index < _filters.Length)
        {
            return _filters[index].RenderAsync(shape, output, new ShapeRenderNext(this, index + 1));
        }

        if (!shape.IsDisplaying)
        {
            shape.IsDisplaying = true;

            var displaying = DisplayingAsync(shape);

            if (!displaying.IsCompletedSuccessfully)
            {
                return AwaitedAsync(this, displaying, shape, output);
            }
        }

        return RenderTemplateAsync(shape, output, shape.Wrappers.Count - 1);

        static async ValueTask AwaitedAsync(ShapeRenderer renderer, ValueTask displaying, Shape shape, TextWriter output)
        {
            await displaying;
            await renderer.RenderTemplateAsync(shape, output, shape.Wrappers.Count - 1);
        }
    }

    /// <summary>
    /// Renders the template of a shape, or the one of its wrapper at an index, which renders the next one.
    /// </summary>
    internal ValueTask RenderTemplateAsync(Shape shape, TextWriter output, int index)
    {
        for (; index >= 0; index--)
        {
            // A wrapper without any template is ignored.
            if (_bindings.Resolve(shape.Wrappers[index], AlternateSet.Empty) is { } wrapper)
            {
                return wrapper.RenderAsync(new ShapeRenderContext(this, shape, output, index));
            }
        }

        var binding = _bindings.Resolve(shape.Type, shape.Alternates);

        return binding is null
            ? ThrowNotFoundAsync(shape)
            : binding.RenderAsync(new ShapeRenderContext(this, shape, output, ShapeRenderContext.TemplateIndex));
    }

    internal async ValueTask CaptureChildContentAsync(Shape shape, int index)
    {
        var writer = CreateBuffer();

        await RenderTemplateAsync(shape, writer, index);

        // It is set afterwards, as the wrapped template can be another wrapper.
        shape.ChildContent = writer;
    }

    private ValueTask DisplayingAsync(Shape shape)
    {
        var descriptor = _shapeTable.GetDescriptor(shape.Type);

        if (descriptor is { Wrappers.Count: > 0 })
        {
            shape.Wrappers = descriptor.Wrappers.AddRange(shape.Wrappers);
        }

        IReadOnlyList<Func<ShapeDisplayContext, ValueTask>> handlers = descriptor?.Displaying ?? [];

        for (var i = 0; i < handlers.Count; i++)
        {
            var task = handlers[i](new ShapeDisplayContext(shape, Services));

            if (!task.IsCompletedSuccessfully)
            {
                return AwaitedAsync(this, task, handlers, i + 1, shape);
            }
        }

        return shape.DisplayingHandlers is null ? ValueTask.CompletedTask : InvokeHandlersAsync(shape);

        static async ValueTask AwaitedAsync(
            ShapeRenderer renderer,
            ValueTask task,
            IReadOnlyList<Func<ShapeDisplayContext, ValueTask>> handlers,
            int index,
            Shape shape)
        {
            await task;

            for (; index < handlers.Count; index++)
            {
                await handlers[index](new ShapeDisplayContext(shape, renderer.Services));
            }

            if (shape.DisplayingHandlers is not null)
            {
                await InvokeHandlersAsync(shape);
            }
        }

        static async ValueTask InvokeHandlersAsync(Shape shape)
        {
            foreach (var handler in shape.DisplayingHandlers)
            {
                await handler(shape);
            }
        }
    }

    private async ValueTask InitializeAndRenderAsync(Shape shape, TextWriter output)
    {
        _shapeTable = await _themeManager.GetShapeTableAsync(_shapeTableManager);

        var bindings = _shapeTable.ResolvedBindings;

        // The templates of the first source have the highest priority.
        foreach (var source in _templateSources.Reverse())
        {
            if (await source.GetTemplatesAsync() is { Templates.Count: > 0 } templates)
            {
                bindings = bindings.WithTemplates(templates);
            }
        }

        _bindings = bindings;

        await RenderAsync(shape, output);
    }

    private async ValueTask RenderWithDiagnosticsAsync(Shape shape, TextWriter output)
    {
        var shapeType = shape.Type;
        var binding = _bindings.Resolve(shapeType, shape.Alternates);

        DisplayManagementDiagnostics.ShapesRendered.Add(1);

        using var activity = DisplayManagementDiagnostics.ActivitySource.StartActivity("Render shape");

        if (activity is not null)
        {
            activity.DisplayName = $"Render shape {shapeType}";
            activity.SetTag("orchardcore.shape.type", shapeType);
        }

        var startTimestamp = Stopwatch.GetTimestamp();

        // The template is only known once the handlers of the shape ran, so the comment is written afterwards.
        var writer = _writeDebugInformation ? CreateBuffer() : null;

        try
        {
            await RenderFilterAsync(shape, writer ?? output, 0);

            binding = _bindings.Resolve(shapeType, shape.Alternates);

            if (writer is not null)
            {
                WriteDebugInformation(shape, binding, writer, output);
            }
        }
        finally
        {
            var elapsed = Stopwatch.GetElapsedTime(startTimestamp);

            if (DisplayManagementDiagnostics.ShapeRenderDuration.Enabled)
            {
                DisplayManagementDiagnostics.ShapeRenderDuration.Record(
                    elapsed.TotalSeconds,
                    new KeyValuePair<string, object>("orchardcore.shape.type", shapeType));
            }

            // A shape already traced by the display management source isn't traced twice.
            if (activity is null)
            {
                ShapeTelemetry.RecordSlow(shapeType, binding, elapsed, GetSlowShapeThreshold());
            }
            else if (binding is not null)
            {
                activity.SetTag("orchardcore.shape.binding", binding.BindingSource);
            }
        }
    }

    private TimeSpan GetSlowShapeThreshold()
        => _slowShapeThreshold ??= Services.GetService<IOptions<OrchardCoreTelemetryOptions>>()?.Value.SlowShapeThreshold
            ?? new OrchardCoreTelemetryOptions().SlowShapeThreshold;

    private void WriteDebugInformation(Shape shape, ShapeBinding binding, ViewBufferTextWriterContent content, TextWriter output)
    {
        var bindings = shape.Wrappers
            .Select(wrapper => _bindings.Resolve(wrapper, AlternateSet.Empty))
            .Prepend(binding)
            .Where(binding => binding is not null)
            .Select(DescribeBinding);

        output.Write($"<!--shape-start type:{WebUtility.HtmlEncode(shape.Type)} bindings:{string.Join(" | ", bindings)} -->");
        output.WriteHtml(content, HtmlEncoder);
        output.Write($"<!--shape-end type:{WebUtility.HtmlEncode(shape.Type)} -->");
    }

    private static string DescribeBinding(ShapeBinding binding)
    {
        var source = string.IsNullOrEmpty(binding.BindingSource) ? "unknown" : binding.BindingSource;
        var engine = Path.GetExtension(source).ToLowerInvariant() switch
        {
            ".cshtml" => "razor",
            ".liquid" => "liquid",
            _ => "code",
        };

        return $"{WebUtility.HtmlEncode(binding.BindingName)} => {WebUtility.HtmlEncode(source)} ({engine})";
    }

    private async ValueTask ThrowNotFoundAsync(Shape shape)
    {
        var theme = await _themeManager.GetThemeAsync();

        throw new InvalidOperationException($"The shape type '{shape.Type}' is not found for the theme '{theme?.Id}'");
    }
}
