using System.Collections.Concurrent;
using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Razor.Internal;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using OrchardCore.DisplayManagement.Descriptors.ShapeTemplateStrategy;
using OrchardCore.DisplayManagement.Extensions;
using IMvcRazorPage = Microsoft.AspNetCore.Mvc.Razor.IRazorPage;

namespace OrchardCore.DisplayManagement.Razor;

/// <summary>
/// Renders the shape templates that are Razor files.
/// </summary>
/// <remarks>
/// <para>
/// A template is executed directly, instead of as a partial view, as it writes to the output of the shape that
/// contains it.
/// </para>
/// <para>
/// Creating a page and injecting its services costs more than executing most templates, and many templates render
/// several shapes of a page, for instance the items of a list. So the pages are used again in the same scope.
/// </para>
/// </remarks>
public sealed class RazorShapeTemplateViewEngine : IShapeTemplateViewEngine
{
    // Maps the relative paths of the shape templates to their view paths, to not allocate them on each rendering.
    private static readonly ConcurrentDictionary<string, string> s_viewPaths = new(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<Type, bool> s_reusable = new();

    private readonly IEnumerable<IRazorViewExtensionProvider> _viewExtensionProviders;
    private readonly IRazorViewEngine _razorViewEngine;
    private readonly IRazorPageActivator _pageActivator;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ViewContextAccessor _viewContextAccessor;
    private readonly ITempDataDictionaryFactory _tempDataDictionaryFactory;
    private readonly IModelMetadataProvider _modelMetadataProvider;

    // The pages that finished rendering a shape. A template can render itself, so there can be several ones.
    private readonly Dictionary<string, Stack<ActivatedPage>> _pages = new(StringComparer.Ordinal);

    public RazorShapeTemplateViewEngine(
        IEnumerable<IRazorViewExtensionProvider> viewExtensionProviders,
        IRazorViewEngine razorViewEngine,
        IRazorPageActivator pageActivator,
        IHttpContextAccessor httpContextAccessor,
        ViewContextAccessor viewContextAccessor,
        ITempDataDictionaryFactory tempDataDictionaryFactory,
        IModelMetadataProvider modelMetadataProvider)
    {
        _viewExtensionProviders = viewExtensionProviders;
        _razorViewEngine = razorViewEngine;
        _pageActivator = pageActivator;
        _httpContextAccessor = httpContextAccessor;
        _viewContextAccessor = viewContextAccessor;
        _tempDataDictionaryFactory = tempDataDictionaryFactory;
        _modelMetadataProvider = modelMetadataProvider;
    }

    /// <inheritdoc />
    public IEnumerable<string> TemplateFileExtensions
    {
        get
        {
            yield return RazorViewEngine.ViewExtension;

            foreach (var provider in _viewExtensionProviders)
            {
                yield return provider.ViewExtension;
            }
        }
    }

    /// <inheritdoc />
    public ValueTask RenderAsync(string relativePath, ShapeRenderContext context)
    {
        // It is null outside of a view, for instance when an endpoint renders a shape.
        return _viewContextAccessor.ViewContext is { } parent
            ? RenderAsync(relativePath, context, parent)
            : RenderOutsideViewAsync(relativePath, context);
    }

    private async ValueTask RenderOutsideViewAsync(string relativePath, ShapeRenderContext context)
    {
        var httpContext = _httpContextAccessor.HttpContext
            ?? throw new InvalidOperationException($"The template '{relativePath}' can't be rendered without an 'HttpContext'.");

        var parent = new ViewContext(
            await httpContext.GetActionContextAsync(),
            NullView.Instance,
            new ViewDataDictionary(_modelMetadataProvider, new ModelStateDictionary()),
            _tempDataDictionaryFactory.GetTempData(httpContext),
            TextWriter.Null,
            new HtmlHelperOptions());

        await RenderAsync(relativePath, context, parent);
    }

    private ValueTask RenderAsync(string relativePath, ShapeRenderContext context, ViewContext parent)
    {
        var page = GetPage(relativePath, context, parent);

        Task task;

        try
        {
            task = page.Page.ExecuteAsync();
        }
        catch
        {
            _viewContextAccessor.ViewContext = parent;

            throw;
        }

        if (!task.IsCompletedSuccessfully)
        {
            return AwaitedAsync(task, page, relativePath, parent);
        }

        ReleasePage(page, relativePath, parent);

        return ValueTask.CompletedTask;
    }

    private async ValueTask AwaitedAsync(Task task, ActivatedPage page, string relativePath, ViewContext parent)
    {
        try
        {
            await task;
        }
        catch
        {
            // The state of the page is unknown, so it isn't used again.
            _viewContextAccessor.ViewContext = parent;

            throw;
        }

        ReleasePage(page, relativePath, parent);
    }

    private ActivatedPage GetPage(string relativePath, ShapeRenderContext context, ViewContext parent)
    {
        if (_pages.TryGetValue(relativePath, out var pages) &&
            pages.TryPeek(out var page) &&
            ReferenceEquals(page.ViewContext.ViewData.ModelState, parent.ViewData.ModelState))
        {
            pages.Pop();

            page.Template.SetShape(context, page.ViewContext.ViewData, parent.ViewData);
            page.ViewContext.FormContext = GetFormContext(parent);
            page.ViewContext.ClientValidationEnabled = parent.ClientValidationEnabled;
            page.ViewContext.ViewData.TemplateInfo.HtmlFieldPrefix = context.Shape.Prefix;
            page.ViewContext.Writer = context.Output;

            _viewContextAccessor.ViewContext = page.ViewContext;

            return page;
        }

        return CreatePage(relativePath, context, parent);
    }

    private ActivatedPage CreatePage(string relativePath, ShapeRenderContext context, ViewContext parent)
    {
        var viewPath = s_viewPaths.GetOrAdd(relativePath, static path => Path.ChangeExtension("/" + path, RazorViewEngine.ViewExtension));
        var result = _razorViewEngine.GetView(executingFilePath: null, viewPath, isMainPage: false);

        if (result.View is not RazorView view)
        {
            throw new InvalidOperationException($"The template '{viewPath}' is not found.");
        }

        var page = view.RazorPage;
        var template = page as IShapeTemplatePage;
        var viewData = template?.SetShape(context, viewData: null, parent.ViewData)
            ?? new ViewDataDictionary<object>(parent.ViewData, context.Shape.Model);

        viewData.TemplateInfo.HtmlFieldPrefix = context.Shape.Prefix;

        var viewContext = new ViewContext(parent, view, viewData, context.Output)
        {
            ExecutingFilePath = page.Path,
            FormContext = GetFormContext(parent),
        };

        page.ViewContext = viewContext;
        _pageActivator.Activate(page, viewContext);

        return new ActivatedPage(page, template, viewContext);
    }

    // The tag helpers move the hidden fields of the checkboxes to the end of the form. The output of a shape has to be
    // complete, as it can be captured or cached, so a shape doesn't use the form of the page that contains it.
    private static FormContext GetFormContext(ViewContext parent)
        => parent.FormContext.CanRenderAtEndOfForm ? new FormContext() : parent.FormContext;

    private void ReleasePage(ActivatedPage page, string relativePath, ViewContext parent)
    {
        _viewContextAccessor.ViewContext = parent;

        if (page.Template is null || !s_reusable.GetOrAdd(page.Page.GetType(), IsReusable))
        {
            return;
        }

        if (!_pages.TryGetValue(relativePath, out var pages))
        {
            _pages[relativePath] = pages = new Stack<ActivatedPage>();
        }

        pages.Push(page);
    }

    // A template can declare fields and properties in '@functions', which would keep the values of the previous shape.
    // The other ones are the injected services and what the Razor compiler generates to run the tag helpers.
    private static bool IsReusable(Type type)
    {
        for (; type is not null && !IsBasePage(type); type = type.BaseType)
        {
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                if (!field.Name.StartsWith("__", StringComparison.Ordinal) && !IsInjected(type, field))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool IsBasePage(Type type)
        => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(RazorPage<>);

    // The name of the field of an automatic property is '<Name>k__BackingField'.
    private static bool IsInjected(Type type, FieldInfo field)
        => field.Name.StartsWith('<') &&
            type.GetProperty(field.Name[1..field.Name.IndexOf('>')], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                ?.IsDefined(typeof(RazorInjectAttribute)) == true;

    private sealed class ActivatedPage
    {
        public ActivatedPage(IMvcRazorPage page, IShapeTemplatePage template, ViewContext viewContext)
        {
            Page = page;
            Template = template;
            ViewContext = viewContext;
        }

        public IMvcRazorPage Page { get; }

        /// <summary>
        /// The same page, or <see langword="null"/> when it doesn't inherit from the page of the display management.
        /// </summary>
        public IShapeTemplatePage Template { get; }

        public ViewContext ViewContext { get; }
    }

    private sealed class NullView : IView
    {
        public static readonly NullView Instance = new();

        public string Path => string.Empty;

        public Task RenderAsync(ViewContext context) => Task.CompletedTask;
    }
}
