using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.DisplayManagement.Html;
using OrchardCore.DisplayManagement.Title;
using OrchardCore.Localization;
using OrchardCore.Settings;

namespace OrchardCore.DisplayManagement.Razor;

/// <summary>
/// The base class of the Razor views, and of the Razor templates of shapes.
/// </summary>
/// <typeparam name="TModel">
/// The type of the model of the view, or of the shape. Use <see cref="DisplayManagement.Shape"/> in the template of a
/// shape that has no model.
/// </typeparam>
public abstract class RazorPage<TModel> : Microsoft.AspNetCore.Mvc.Razor.RazorPage<TModel>, IRazorPage, IShapeTemplatePage
{
    private ShapeRenderContext _shapeContext;
    private IShapeRenderer _shapeRenderer;
    private IOrchardDisplayHelper _orchardHelper;
    private ISite _site;

    public override ViewContext ViewContext
    {
        get => base.ViewContext;
        set
        {
            // We make the ViewContext available to other sub-systems that need it.
            var viewContextAccessor = value.HttpContext.RequestServices.GetService<ViewContextAccessor>();
            base.ViewContext = viewContextAccessor.ViewContext = value;
        }
    }

    /// <summary>
    /// The shape this template renders, or <see langword="null"/> in a view that isn't the template of a shape.
    /// </summary>
    public Shape Shape => _shapeContext.Shape;

    // A view that isn't the template of a shape would silently render nothing, for instance the one of an action that
    // displays the zones of its model.
    private Shape TemplateShape
        => Shape ?? throw new InvalidOperationException(
            $"The view '{Path}' is not the template of a shape. Use 'DisplayAsync(shape.GetZone(name))' to render a zone of another shape.");

    private IShapeRenderer ShapeRenderer
        => _shapeRenderer ??= Context.RequestServices.GetRequiredService<IShapeRenderer>();

    /// <summary>
    /// Renders a shape where it is called. Nothing is rendered when the shape is <see langword="null"/>.
    /// </summary>
    /// <remarks>
    /// Use <see cref="CaptureAsync(Shape)"/> to get the content instead, for instance in the value of an attribute.
    /// </remarks>
    /// <param name="shape">The shape.</param>
    /// <example>
    /// <code>
    /// @await DisplayAsync(Model.Editor)
    /// @await DisplayAsync(new Shape("DateTime", new DateTimeModel { Utc = Model.CreatedUtc }))
    /// </code>
    /// </example>
    public ValueTask<WrittenContent> DisplayAsync(Shape shape)
        => WrittenAsync(ShapeRenderer.RenderAsync(shape, Output));

    /// <summary>
    /// Renders a shape as another type where it is called, for instance when a template only changes the model and lets
    /// a more generic one render it.
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <param name="shapeType">The type of the shape to render.</param>
    /// <example>
    /// <code>
    /// @await DisplayAsAsync(Shape, "Pager_Link")
    /// </code>
    /// </example>
    public ValueTask<WrittenContent> DisplayAsAsync(Shape shape, string shapeType)
        => DisplayAsync(shape?.WithType(shapeType));

    /// <summary>
    /// Renders the items of a shape where it is called.
    /// </summary>
    /// <param name="shape">The shape that holds the items, or <see langword="null"/> to use the shape of this template.</param>
    public async ValueTask<WrittenContent> DisplayItemsAsync(Shape shape = null)
    {
        shape ??= TemplateShape;

        foreach (var item in shape.Items)
        {
            await ShapeRenderer.RenderAsync(item, Output);
        }

        return default;
    }

    /// <summary>
    /// Renders a zone of the shape of this template where it is called. Nothing is rendered when the zone is empty.
    /// </summary>
    /// <param name="name">The name of the zone.</param>
    public ValueTask<WrittenContent> DisplayZoneAsync(string name)
        => DisplayAsync(TemplateShape.GetZone(name));

    /// <summary>
    /// Renders what this template wraps where it is called, when it is the template of a wrapper.
    /// </summary>
    public ValueTask<WrittenContent> DisplayChildContentAsync()
    {
        _ = TemplateShape;

        // The output changes in the body of the tag helpers.
        return WrittenAsync(_shapeContext.WithOutput(Output).RenderChildContentAsync());
    }

    /// <summary>
    /// Whether a zone of the shape of this template has something to render.
    /// </summary>
    /// <param name="name">The name of the zone.</param>
    public bool HasZone(string name) => TemplateShape.HasZone(name);

    /// <summary>
    /// Renders a shape to some content, without writing it to the page.
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <returns>The content, which is never <see langword="null"/>.</returns>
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

        // It keeps the strings of the templates instead of copying them.
        StartTagHelperWritingScope(HtmlEncoder);

        try
        {
            await ShapeRenderer.RenderAsync(shape, Output);
        }
        catch
        {
            EndTagHelperWritingScope();

            throw;
        }

        return EndTagHelperWritingScope();
    }

    /// <summary>
    /// Ignores the content that was already written.
    /// </summary>
#pragma warning disable CA1822, IDE0060 // Razor calls it on the page, with the value of the expressions.
    public void Write(WrittenContent content)
    {
    }
#pragma warning restore CA1822, IDE0060

    ViewDataDictionary IShapeTemplatePage.SetShape(ShapeRenderContext context, ViewDataDictionary viewData, ViewDataDictionary parentViewData)
    {
        _shapeContext = context;

        var model = context.Shape.GetModel<TModel>();

        if (viewData is null)
        {
            return new ViewDataDictionary<TModel>(parentViewData, model);
        }

        // The page already rendered a shape in this request, it only needs the values of the new one.
        viewData.Clear();

        foreach (var entry in parentViewData)
        {
            viewData.Add(entry);
        }

        viewData.Model = model;

        return viewData;
    }

    private static ValueTask<WrittenContent> WrittenAsync(ValueTask task)
    {
        return task.IsCompletedSuccessfully ? default : AwaitedAsync(task);

        static async ValueTask<WrittenContent> AwaitedAsync(ValueTask task)
        {
            await task;

            return default;
        }
    }

    public IOrchardDisplayHelper Orchard
        => _orchardHelper ??= new OrchardDisplayHelper(Context, ShapeRenderer);

    private Shape _themeLayout;

    /// <summary>
    /// The layout of the page, to add shapes to its zones.
    /// </summary>
    public Shape ThemeLayout
    {
        get => _themeLayout ??= Context.Features.Get<RazorViewFeature>()?.ThemeLayout;
        set => _themeLayout = value;
    }

    /// <summary>
    /// The shape type or alternate that renders the layout of the page.
    /// </summary>
    public string ViewLayout
    {
        get => ThemeLayout is { } layout ? layout.Alternates is { Count: > 0 } alternates ? alternates[^1] : layout.Type : string.Empty;
        set
        {
            if (ThemeLayout is { } layout)
            {
                layout.Alternates = layout.Alternates.Remove(value).Add(value);
            }
        }
    }

    private IPageTitleBuilder _pageTitleBuilder;

    public IPageTitleBuilder Title
        => _pageTitleBuilder ??= Context.RequestServices.GetRequiredService<IPageTitleBuilder>();

    private IViewLocalizer _t;

    /// <summary>
    /// The <see cref="IViewLocalizer"/> instance for the current view.
    /// </summary>
    public IViewLocalizer T
    {
        get
        {
            if (_t == null)
            {
                _t = Context.RequestServices.GetRequiredService<IViewLocalizer>();
                ((IViewContextAware)_t).Contextualize(ViewContext);
            }

            return _t;
        }
    }

    /// <summary>
    /// Translates a shared source using its declaring context and the current tenant's HTML localizer factory.
    /// </summary>
    /// <param name="source">The shared source to translate, such as <see cref="CommonLocalizationSources.Save"/>.</param>
    /// <param name="arguments">The format arguments, HTML encoded when rendered.</param>
    /// <returns>The translated HTML string, or <see langword="null"/> when the source is null.</returns>
    /// <remarks>
    /// Like <see cref="T"/>, this preserves trusted markup in the translation. Use a string localizer factory
    /// for plain text that must be HTML encoded by the rendering layer.
    /// </remarks>
    [SkipLocalizationExtraction]
    public LocalizedHtmlString Localize(LocalizationSource source, params object[] arguments)
        => Context.RequestServices.GetRequiredService<IHtmlLocalizerFactory>().Localize(source, arguments);

    /// <summary>
    /// Names a format argument of a localized string for translators, for example
    /// <c>T["Hello {0}", Arg("user name", user.Name)]</c>. It has no effect at runtime.
    /// </summary>
    /// <typeparam name="TValue">The type of the argument.</typeparam>
    /// <param name="name">The name describing the argument. Must be a compile-time constant to be extracted.</param>
    /// <param name="value">The value of the argument.</param>
    /// <returns><paramref name="value"/>, unchanged.</returns>
    public static TValue Arg<TValue>(string name, TValue value) => OrchardCore.Localization.LocalizationMetadata.Arg(name, value);

    /// <summary>
    /// Names the count of a plural message and declares the range of values it can take, for translators, for example
    /// <c>T.Plural(Arg("hours", hours, 0, 23), "1 hour", "{0} hours")</c>. It has no effect at runtime.
    /// </summary>
    /// <param name="name">The name describing the count. Must be a compile-time constant to be extracted.</param>
    /// <param name="value">The count of the plural message.</param>
    /// <param name="min">The smallest value of the count. Must be a non-negative compile-time constant to be extracted.</param>
    /// <param name="max">The largest value of the count. Must be a compile-time constant, not smaller than
    /// <paramref name="min"/>, to be extracted.</param>
    /// <returns><paramref name="value"/>, unchanged.</returns>
    public static int Arg(string name, int value, int min, int max) => OrchardCore.Localization.LocalizationMetadata.Arg(name, value, min, max);

    /// <summary>
    /// Adds a segment to the title and returns all segments.
    /// </summary>
    /// <param name="segment">The segment to add to the title.</param>
    /// <param name="position">Optional. The position of the segment in the title.</param>
    /// <param name="separator">The html string that should separate all segments.</param>
    /// <returns>And <see cref="IHtmlContent"/> instance representing the full title.</returns>
    public IHtmlContent RenderTitleSegments(IHtmlContent segment, string position = "0", IHtmlContent separator = null)
    {
        Title.AddSegment(segment, position);

        return Title.GenerateTitle(separator);
    }

    /// <summary>
    /// Adds a segment to the title and returns all segments.
    /// </summary>
    /// <param name="segment">The segment to add to the title.</param>
    /// <param name="position">Optional. The position of the segment in the title.</param>
    /// <param name="separator">The html string that should separate all segments.</param>
    /// <returns>And <see cref="IHtmlContent"/> instance representing the full title.</returns>
    public IHtmlContent RenderTitleSegments(string segment, string position = "0", IHtmlContent separator = null)
    {
        if (!string.IsNullOrEmpty(segment))
        {
            Title.AddSegment(new HtmlContentString(segment), position);
        }

        return Title.GenerateTitle(separator);
    }

    /// <summary>
    /// Renders the content zone of the layout.
    /// </summary>
    public IHtmlContent RenderLayoutBody()
        => base.RenderBody();

    /// <summary>
    /// Creates a <see cref="TagBuilder"/> to render a shape.
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <returns>A new <see cref="TagBuilder"/>.</returns>
    public static TagBuilder Tag(Shape shape)
        => shape.GetTagBuilder();

    /// <summary>
    /// Creates a <see cref="TagBuilder"/> to render a shape.
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <param name="tag">The tag name to use.</param>
    /// <returns>A new <see cref="TagBuilder"/>.</returns>
    public static TagBuilder Tag(Shape shape, string tag)
        => shape.GetTagBuilder(tag);

    /// <summary>
    /// In a Razor layout page, renders the portion of a content page that is not within a named zone.
    /// </summary>
    public ValueTask<WrittenContent> RenderBodyAsync()
        => DisplayAsync(ThemeLayout.GetZone("Content"));

    /// <summary>
    /// Whether a zone of the layout has something to render.
    /// </summary>
    /// <param name="name">The name of the zone.</param>
    public new bool IsSectionDefined(string name)
    {
        // We can replace the base implementation as it can't be called on a view that is not an actual MVC Layout.
        ArgumentNullException.ThrowIfNull(name);

        return ThemeLayout.HasZone(name);
    }

    /// <summary>
    /// Renders a zone of the layout where it is called.
    /// </summary>
    /// <param name="name">The name of the zone to render.</param>
    /// <param name="required">Whether to throw when the zone doesn't exist.</param>
    public new ValueTask<WrittenContent> RenderSectionAsync(string name, bool required = true)
    {
        // We can replace the base implementation as it can't be called on a view that is not an actual MVC Layout.
        ArgumentNullException.ThrowIfNull(name);

        var zone = ThemeLayout.GetZone(name);

        if (required && zone is null)
        {
            throw new InvalidOperationException("Zone not found: " + name);
        }

        return DisplayAsync(zone);
    }

    public static object OrDefault(object text, object other)
    {
        if (text == null || Convert.ToString(text) == "")
        {
            return other;
        }

        return text;
    }

    /// <summary>
    /// Returns the full escaped path of the current request.
    /// </summary>
    public string FullRequestPath
        => Context.Request.PathBase + Context.Request.Path + Context.Request.QueryString;

    /// <summary>
    /// Gets the <see cref="ISite"/> instance.
    /// </summary>
    public ISite Site
        => _site ??= Context.Features.Get<RazorViewFeature>()?.Site;
}

/// <summary>
/// The base class of the Razor views and templates that don't declare the type of their model.
/// </summary>
public abstract class RazorPage : RazorPage<dynamic>;
