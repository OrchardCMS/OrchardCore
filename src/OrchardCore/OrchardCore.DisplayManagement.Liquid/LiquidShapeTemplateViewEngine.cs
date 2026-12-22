using System.Collections.Concurrent;
using System.Text.Encodings.Web;
using Fluid;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Options;
using OrchardCore.DisplayManagement.Descriptors.ShapeTemplateStrategy;
using OrchardCore.DisplayManagement.Extensions;
using OrchardCore.DisplayManagement.Html;
using OrchardCore.Environment.Shell.Scope;

namespace OrchardCore.DisplayManagement.Liquid;

/// <summary>
/// Renders the Liquid shape templates with Fluid directly, instead of rendering a Razor page as a partial view
/// for each of them, which creates and initializes many MVC objects for each rendered shape.
/// </summary>
public class LiquidShapeTemplateViewEngine : IShapeTemplateViewEngine
{
    private static readonly ConcurrentDictionary<string, LiquidShapeTemplateView> s_views = new(StringComparer.Ordinal);

    private readonly ViewContextAccessor _viewContextAccessor;
    private readonly LiquidTemplateContextAccessor _templateContextAccessor;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IServiceProvider _serviceProvider;
    private readonly TemplateOptions _templateOptions;
    private readonly HtmlEncoder _htmlEncoder;

    public LiquidShapeTemplateViewEngine(
        ViewContextAccessor viewContextAccessor,
        LiquidTemplateContextAccessor templateContextAccessor,
        IHttpContextAccessor httpContextAccessor,
        IServiceProvider serviceProvider,
        IOptions<TemplateOptions> templateOptions,
        HtmlEncoder htmlEncoder)
    {
        _viewContextAccessor = viewContextAccessor;
        _templateContextAccessor = templateContextAccessor;
        _httpContextAccessor = httpContextAccessor;
        _serviceProvider = serviceProvider;
        _templateOptions = templateOptions.Value;
        _htmlEncoder = htmlEncoder;
    }

    /// <inheritdoc />
    public IEnumerable<string> TemplateFileExtensions => [LiquidViewTemplate.ViewExtension];

    /// <inheritdoc />
    public async ValueTask RenderAsync(string relativePath, ShapeRenderContext context)
    {
        var view = s_views.GetOrAdd(relativePath, static path => new LiquidShapeTemplateView('/' + path));
        var template = await LiquidViewTemplate.GetTemplateAsync(view.TemplatePath, _serviceProvider);

        await context.CaptureChildContentAsync();

        var previousViewContext = _viewContextAccessor.ViewContext;

        // It is null outside of a view, for instance when an endpoint renders a shape.
        var parentViewContext = previousViewContext ??
            LiquidViewTemplateExtensions.GetViewContext(await _httpContextAccessor.HttpContext.GetActionContextAsync());

        // The template gets its own view data, whose model is the one of the shape, e.g. for the model expressions of
        // the tag helpers, and whose prefix is the one of the shape.
        var viewData = new ViewDataDictionary<object>(parentViewContext.ViewData, context.Shape.Model);
        viewData.TemplateInfo.HtmlFieldPrefix = context.Shape.Prefix;

        // A template rendered by another Liquid one writes to its output.
        var content = context.Output as ViewBufferTextWriterContent;
        var isOutput = content is not null;

        if (!isOutput)
        {
            // The writer of a Razor page keeps the content instead of copying it, so it is only disposed with the scope.
            content = new ViewBufferTextWriterContent(releaseOnWrite: false);
            ShellScope.Current.RegisterBeforeDispose(scope => content.Dispose());
        }

        // The view context is the current one while the template is rendered, and its executing file path is the one of
        // its Razor page, e.g. to localize the template. The hidden fields of the checkboxes are not moved to the end of
        // the form that contains the shape, as the output of a shape can be captured or cached.
        var viewContext = new ViewContext(parentViewContext, view, viewData, content)
        {
            ExecutingFilePath = view.Path,
            FormContext = parentViewContext.FormContext.CanRenderAtEndOfForm ? new FormContext() : parentViewContext.FormContext,
        };

        _viewContextAccessor.ViewContext = viewContext;

        try
        {
            // The context is shared by all the templates of the request, each one is rendered in its own scope.
            var templateContext = _templateContextAccessor.GetContext(_templateOptions);

            await templateContext.InvokeInScopeAsync(
                viewContext,
                context.Shape,
                static state => state.Template.RenderAsync(state.Content, state.HtmlEncoder, state.Context),
                (Template: template, Content: content, HtmlEncoder: _htmlEncoder, Context: templateContext));
        }
        finally
        {
            _viewContextAccessor.ViewContext = previousViewContext;
        }

        if (!isOutput)
        {
            context.Write(content);
        }
    }

    /// <summary>
    /// The view of a Liquid shape template, which is only used to describe it in its view context.
    /// </summary>
    private sealed class LiquidShapeTemplateView : IView
    {
        public LiquidShapeTemplateView(string templatePath)
        {
            TemplatePath = templatePath;
            Path = System.IO.Path.ChangeExtension(templatePath, RazorViewEngine.ViewExtension);
        }

        /// <summary>
        /// Gets the path of the Liquid template file.
        /// </summary>
        public string TemplatePath { get; }

        /// <summary>
        /// Gets the path of the Razor page of the template.
        /// </summary>
        public string Path { get; }

        public Task RenderAsync(ViewContext context)
            => throw new NotSupportedException("A Liquid shape template is rendered by the 'LiquidShapeTemplateViewEngine'.");
    }
}
