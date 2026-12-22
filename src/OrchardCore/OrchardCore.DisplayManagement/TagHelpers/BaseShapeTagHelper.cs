using Microsoft.AspNetCore.Razor.TagHelpers;
using OrchardCore.Mvc.Utilities;

namespace OrchardCore.DisplayManagement.TagHelpers;

public abstract class BaseShapeTagHelper : TagHelper
{
    protected const string PropertyDictionaryName = "prop-all";
    protected const string PropertyPrefix = "prop-";

    private static readonly HashSet<string> s_internalProperties =
    [
        "id",
        "alternate",
        "wrapper",
        "cache-id",
        "cache-context",
        "cache-tag",
        "cache-fixed-duration",
        "cache-sliding-duration",
    ];

    private static readonly char[] s_separators = [',', ' '];

    private readonly IShapeRenderer _shapeRenderer;

    public string Type { get; set; }

    // The following properties are declared as internal to prevent any attribute with a
    // matching name from being automatically bound and removed from the output attributes,
    // and then not added to the arguments of the shape we are building.

    internal string Cache { get; set; }

    internal TimeSpan? FixedDuration { get; set; }

    internal TimeSpan? SlidingDuration { get; set; }

    internal string Context { get; set; }

    internal string Tag { get; set; }

    protected BaseShapeTagHelper(IShapeRenderer shapeRenderer)
    {
        _shapeRenderer = shapeRenderer;
    }

    /// <summary>
    /// Sets the properties of the model of the shape.
    /// </summary>
    [HtmlAttributeName(PropertyDictionaryName, DictionaryAttributePrefix = PropertyPrefix)]
    public IDictionary<string, object> Properties { get; set; } = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

    public override async Task ProcessAsync(TagHelperContext tagHelperContext, TagHelperOutput output)
    {
        var arguments = new ShapeArguments();

        // These prefixed properties are bound with their original type and not converted to strings
        foreach (var property in Properties)
        {
            var normalizedName = property.Key.ToPascalCaseDash();
            arguments.Add(normalizedName, property.Value);
        }

        // Extract all other attributes from the tag helper, which are passed as strings
        foreach (var pair in output.Attributes)
        {
            // Check it's not a reserved property name
            if (!s_internalProperties.Contains(pair.Name))
            {
                arguments.TryAdd(pair.Name.ToPascalCaseDash(), pair.Value.ToString());
            }
        }

        if (string.IsNullOrWhiteSpace(Type))
        {
            Type = output.TagName;
        }

        if (string.IsNullOrWhiteSpace(Cache) && output.Attributes.TryGetAttribute("cache-id", out var cacheId))
        {
            Cache = Convert.ToString(cacheId.Value);
        }

        if (string.IsNullOrWhiteSpace(Context) && output.Attributes.TryGetAttribute("cache-context", out var cacheContext))
        {
            Context = Convert.ToString(cacheContext.Value);
        }

        if (string.IsNullOrWhiteSpace(Tag) && output.Attributes.TryGetAttribute("cache-tag", out var cacheTag))
        {
            Tag = Convert.ToString(cacheTag.Value);
        }

        if (!FixedDuration.HasValue && output.Attributes.TryGetAttribute("cache-fixed-duration", out var cashDuration))
        {
            if (TimeSpan.TryParse(Convert.ToString(cashDuration.Value), out var timespan))
            {
                FixedDuration = timespan;
            }
        }

        if (!SlidingDuration.HasValue && output.Attributes.TryGetAttribute("cache-sliding-duration", out var slidingDuration))
        {
            if (TimeSpan.TryParse(Convert.ToString(slidingDuration.Value), out var timespan))
            {
                SlidingDuration = timespan;
            }
        }

        var shape = new Shape(Type, arguments);

        if (output.Attributes.TryGetAttribute("id", out var id))
        {
            shape.Id = Convert.ToString(id.Value);
        }

        if (output.Attributes.TryGetAttribute("alternate", out var alternate))
        {
            shape.AddAlternate(Convert.ToString(alternate.Value));
        }

        if (output.Attributes.TryGetAttribute("wrapper", out var wrapper))
        {
            shape.AddWrapper(Convert.ToString(wrapper.Value));
        }

        if (output.Attributes.TryGetAttribute("display-type", out var displayType))
        {
            shape.DisplayType = Convert.ToString(displayType.Value);
        }

        tagHelperContext.Items[typeof(Shape)] = shape;

        if (!string.IsNullOrWhiteSpace(Cache))
        {
            var cache = shape.Cache(Cache);

            if (FixedDuration.HasValue)
            {
                cache.WithExpiryAfter(FixedDuration.Value);
            }

            if (SlidingDuration.HasValue)
            {
                cache.WithExpirySliding(SlidingDuration.Value);
            }

            if (!string.IsNullOrWhiteSpace(Context))
            {
                var contexts = Context.Split(s_separators, StringSplitOptions.RemoveEmptyEntries);
                cache.AddContext(contexts);
            }

            if (!string.IsNullOrWhiteSpace(Tag))
            {
                var tags = Tag.Split(s_separators, StringSplitOptions.RemoveEmptyEntries);
                cache.AddTag(tags);
            }
        }

        await output.GetChildContentAsync();

        output.Content.SetHtmlContent(await _shapeRenderer.CaptureAsync(shape));

        // We don't want any encapsulating tag around the shape
        output.TagName = null;
    }
}
