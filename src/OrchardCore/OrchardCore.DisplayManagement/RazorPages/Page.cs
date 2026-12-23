using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.DisplayManagement.Html;
using OrchardCore.DisplayManagement.Razor;
using OrchardCore.DisplayManagement.Title;
using OrchardCore.Settings;

namespace OrchardCore.DisplayManagement.RazorPages;

public abstract class Page : Microsoft.AspNetCore.Mvc.RazorPages.Page
{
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

    private IShapeRenderer ShapeRenderer
        => _shapeRenderer ??= HttpContext.RequestServices.GetRequiredService<IShapeRenderer>();

    /// <summary>
    /// Renders a shape where it is called. Nothing is rendered when the shape is <see langword="null"/>.
    /// </summary>
    /// <param name="shape">The shape.</param>
    public async ValueTask<WrittenContent> DisplayAsync(Shape shape)
    {
        await ShapeRenderer.RenderAsync(shape, Output);

        return default;
    }

    /// <summary>
    /// Renders a shape to some content, without writing it to the page.
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <returns>The content, which is never <see langword="null"/>.</returns>
    public ValueTask<IHtmlContent> CaptureAsync(Shape shape) => ShapeRenderer.CaptureAsync(shape);

    /// <summary>
    /// Ignores the content that was already written.
    /// </summary>
#pragma warning disable CA1822, IDE0060 // Razor calls it on the page, with the value of the expressions.
    public void Write(WrittenContent content)
    {
    }
#pragma warning restore CA1822, IDE0060

    public IOrchardDisplayHelper Orchard
        => _orchardHelper ??= new OrchardDisplayHelper(HttpContext, ShapeRenderer);

    private Shape _themeLayout;

    /// <summary>
    /// The layout of the page, to add shapes to its zones.
    /// </summary>
    public Shape ThemeLayout
    {
        get => _themeLayout ??= HttpContext.Features.Get<RazorViewFeature>()?.ThemeLayout;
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

    public IPageTitleBuilder Title => _pageTitleBuilder ??= HttpContext.RequestServices.GetRequiredService<IPageTitleBuilder>();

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
                _t = HttpContext.RequestServices.GetRequiredService<IViewLocalizer>();
                ((IViewContextAware)_t).Contextualize(ViewContext);
            }

            return _t;
        }
    }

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
        Title.AddSegment(new HtmlContentString(segment), position);
        return Title.GenerateTitle(separator);
    }

    /// <summary>
    /// Creates a <see cref="TagBuilder"/> to render a shape.
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <returns>A new <see cref="TagBuilder"/>.</returns>
    public static TagBuilder Tag(Shape shape) => shape.GetTagBuilder();

    /// <summary>
    /// Creates a <see cref="TagBuilder"/> to render a shape.
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <param name="tag">The tag name to use.</param>
    /// <returns>A new <see cref="TagBuilder"/>.</returns>
    public static TagBuilder Tag(Shape shape, string tag) => shape.GetTagBuilder(tag);

    /// <summary>
    /// Check if a zone is defined in the layout or it has items.
    /// </summary>
    /// <param name="name"></param>
    /// <returns></returns>
    public bool IsSectionDefined(string name)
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
    public ValueTask<WrittenContent> RenderSectionAsync(string name, bool required = true)
    {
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
    public string FullRequestPath => HttpContext.Request.PathBase + HttpContext.Request.Path + HttpContext.Request.QueryString;

    /// <summary>
    /// Gets the <see cref="ISite"/> instance.
    /// </summary>
    public ISite Site => _site ??= HttpContext.Features.Get<RazorViewFeature>()?.Site;
}
