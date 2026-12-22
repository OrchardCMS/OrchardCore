using System.Diagnostics;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Html;
using OrchardCore.DisplayManagement.Zones;
using OrchardCore.Environment.Cache;

namespace OrchardCore.DisplayManagement;

/// <summary>
/// A node of the tree that is rendered to produce a page: a type, which selects the template that renders it, the
/// model given to this template, and the child shapes.
/// </summary>
/// <remarks>
/// A shape isn't thread-safe, it belongs to the request or the scope that renders it.
/// </remarks>
[DebuggerDisplay("{Type ?? \"(content)\",nq} ({Model})")]
public sealed class Shape : IPositioned
{
    private const string DefaultZoneType = "Zone";

    // Most shapes don't have any of these, they are allocated when they are first set.
    private List<Shape> _items;
    private List<Shape> _zones;
    private Details _details;
    private AlternateSet _alternates;
    private AlternateSet _wrappers;
    private string _type;
    private bool _sorted;

    /// <summary>
    /// Creates a shape.
    /// </summary>
    /// <param name="type">The type of the shape, which is also the name of its default template.</param>
    /// <param name="model">The model given to the template.</param>
    public Shape(string type, object model = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(type);

        _type = type;
        Model = model;
    }

    private Shape(IHtmlContent content)
    {
        Content = content ?? HtmlString.Empty;
    }

    /// <summary>
    /// Creates a shape that renders some HTML, without any template.
    /// </summary>
    public static Shape FromHtml(IHtmlContent content) => new(content);

    /// <summary>
    /// Creates a shape that renders some text, HTML encoded, without any template.
    /// </summary>
    public static Shape FromText(string text) => new(new HtmlContentString(text ?? string.Empty));

    /// <summary>
    /// The type of the shape, which is also the name of its default template. It is <see langword="null"/> for a
    /// shape created from some content.
    /// </summary>
    /// <remarks>
    /// Prefer <see cref="WithType(string)"/> to render the same model as another shape type in a template.
    /// </remarks>
    public string Type
    {
        get => _type;
        set
        {
            _type = value;

            // The handlers of the other type apply when the shape is rendered again.
            IsDisplaying = false;
        }
    }

    /// <summary>
    /// The model given to the template.
    /// </summary>
    public object Model { get; set; }

    /// <summary>
    /// Content that is rendered instead of using a template, or <see langword="null"/>.
    /// </summary>
    public IHtmlContent Content { get; set; }

    /// <summary>
    /// The name of the shape, to find it among the items of its parent. The name of a zone is the name of its shape.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// The display type the shape was built for, for instance <c>Summary</c>.
    /// </summary>
    public string DisplayType { get; set; }

    /// <summary>
    /// Distinguishes the shapes of the same type, for instance by the name of the content field they render.
    /// </summary>
    public string Differentiator { get; set; }

    /// <summary>
    /// The prefix of the names of the HTML fields the template renders.
    /// </summary>
    public string Prefix { get; set; }

    /// <summary>
    /// The position of the shape among the items of its parent. Set it before adding the shape to its parent.
    /// </summary>
    public string Position { get; set; }

    /// <summary>
    /// The names of the templates that can render this shape instead of the one of its type. The last one that has a
    /// template is used.
    /// </summary>
    public AlternateSet Alternates
    {
        get => _alternates ?? AlternateSet.Empty;
        set => _alternates = value;
    }

    /// <summary>
    /// The names of the shape types rendered around this shape, the first one being the closest to it.
    /// </summary>
    public AlternateSet Wrappers
    {
        get => _wrappers ?? AlternateSet.Empty;
        set => _wrappers = value;
    }

    /// <summary>
    /// The tab the shape is rendered in.
    /// </summary>
    public GroupingMetadata Tab
    {
        get => _details is null ? default : _details.Tab;
        set => EnsureDetails().Tab = value;
    }

    /// <summary>
    /// The card the shape is rendered in.
    /// </summary>
    public GroupingMetadata Card
    {
        get => _details is null ? default : _details.Card;
        set => EnsureDetails().Card = value;
    }

    /// <summary>
    /// The column the shape is rendered in, for instance <c>"Left"</c>, <c>"Left_4"</c> with its width, or
    /// <c>"Left_4;2"</c> with its position too.
    /// </summary>
    public GroupingMetadata Column
    {
        get => _details is null ? default : _details.Column;
        // A string is converted as the one of a tab or a card, which has no width.
        set => EnsureDetails().Column = value.Width is null && (value.Name?.Contains('_') == true || value.Position?.Contains('_') == true)
            ? GroupingMetadata.ParseColumn(value.ToString())
            : value;
    }

    /// <summary>
    /// Describes where the placement of the shape comes from, for diagnostics.
    /// </summary>
    public string PlacementSource
    {
        get => _details?.PlacementSource;
        set => EnsureDetails().PlacementSource = value;
    }

    /// <summary>
    /// The <c>id</c> attribute of the HTML element of the shape.
    /// </summary>
    public string Id
    {
        get => _details?.Id;
        set => EnsureDetails().Id = value;
    }

    /// <summary>
    /// The name of the HTML element of the shape, or <see langword="null"/> to use the one its template chooses.
    /// </summary>
    public string TagName
    {
        get => _details?.TagName;
        set => EnsureDetails().TagName = value;
    }

    /// <summary>
    /// The CSS classes of the HTML element of the shape.
    /// </summary>
    public IList<string> Classes => EnsureDetails().Classes ??= [];

    /// <summary>
    /// The attributes of the HTML element of the shape.
    /// </summary>
    public IDictionary<string, string> Attributes => EnsureDetails().Attributes ??= [];

    /// <summary>
    /// The arguments the shape was created from with a tag helper or a Liquid tag, including the ones that are not
    /// properties of its model, or <see langword="null"/>.
    /// </summary>
    public ShapeArguments Arguments
    {
        get => _details?.Arguments ?? Model as ShapeArguments;
        private set => EnsureDetails().Arguments = value;
    }

    /// <summary>
    /// Sets a property of the model by its name, for the templates that aren't compiled. When the model doesn't have
    /// the property, the value is added to the <see cref="Arguments"/>.
    /// </summary>
    public void SetArgument(string name, object value)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);

        Model ??= new ShapeArguments();

        if (Model is ShapeArguments arguments)
        {
            arguments[name] = value;
        }
        else if (!ShapeArguments.TrySetProperty(Model, name, value))
        {
            (EnsureDetails().Arguments ??= [])[name] = value;
        }
    }

    /// <summary>
    /// What the wrapper that is being rendered wraps, for the templates that can't render it themselves, such as the
    /// Liquid ones, or <see langword="null"/>.
    /// </summary>
    public IHtmlContent ChildContent
    {
        get => _details?.ChildContent;
        internal set => EnsureDetails().ChildContent = value;
    }

    /// <summary>
    /// How the rendered shape is cached, or <see langword="null"/> when it isn't.
    /// </summary>
    public CacheContext CacheContext => _details?.CacheContext;

    /// <summary>
    /// Caches the rendered shape.
    /// </summary>
    /// <param name="cacheId">Identifies the entry in the cache, together with the contexts added to the result.</param>
    /// <returns>The settings of the cache entry.</returns>
    public CacheContext Cache(string cacheId)
    {
        ArgumentException.ThrowIfNullOrEmpty(cacheId);

        var details = EnsureDetails();

        if (details.CacheContext?.CacheId != cacheId)
        {
            details.CacheContext = new CacheContext(cacheId);
        }

        return details.CacheContext;
    }

    /// <summary>
    /// The child shapes, ordered by position. The shapes of the zones are not included.
    /// </summary>
    public IReadOnlyList<Shape> Items
    {
        get
        {
            if (_items is null)
            {
                return [];
            }

            if (!_sorted)
            {
                _items.SortByPosition();
                _sorted = true;
            }

            return _items;
        }
    }

    /// <summary>
    /// Whether the shape has any child.
    /// </summary>
    public bool HasItems => _items is { Count: > 0 };

    /// <summary>
    /// Whether rendering a zone writes something: it has items or some content.
    /// </summary>
    internal bool IsEmpty => !HasItems && Content is null;

    /// <summary>
    /// Adds a child shape.
    /// </summary>
    /// <param name="item">The shape to add. Nothing is added when it is <see langword="null"/>.</param>
    /// <param name="position">
    /// The position of the shape, or <see langword="null"/> to keep the one it has, which is <c>0</c> when it has none.
    /// </param>
    /// <returns>This shape.</returns>
    /// <exception cref="InvalidOperationException">The shape has some content, for instance it is a zone that was already rendered.</exception>
    public Shape Add(Shape item, string position = null)
    {
        if (item is not null)
        {
            if (Content is not null)
            {
                throw new InvalidOperationException($"A shape can't be added to '{Name ?? Type}', as its content is already rendered.");
            }

            item.Position = position ?? item.Position ?? string.Empty;

            (_items ??= []).Add(item);
            _sorted = false;
        }

        return this;
    }

    /// <summary>
    /// Adds some HTML.
    /// </summary>
    public Shape Add(IHtmlContent content, string position = null)
        => content is null ? this : Add(FromHtml(content), position);

    /// <summary>
    /// Adds some text, which is HTML encoded.
    /// </summary>
    public Shape Add(string text, string position = null)
        => text is null ? this : Add(FromText(text), position);

    /// <summary>
    /// Adds child shapes, in the same position.
    /// </summary>
    public Shape AddRange(IEnumerable<Shape> items, string position = null)
    {
        ArgumentNullException.ThrowIfNull(items);

        foreach (var item in items)
        {
            Add(item, position);
        }

        return this;
    }

    /// <summary>
    /// Returns the first item with a name, or <see langword="null"/>.
    /// </summary>
    public Shape GetItem(string name) => _items?.Find(item => item.Name == name);

    /// <summary>
    /// Removes the last item with a name.
    /// </summary>
    /// <returns>Whether an item was removed.</returns>
    public bool RemoveItem(string name)
    {
        var index = _items?.FindLastIndex(item => item.Name == name) ?? -1;

        if (index < 0)
        {
            return false;
        }

        _items.RemoveAt(index);

        return true;
    }

    /// <summary>
    /// Removes all the items.
    /// </summary>
    public void ClearItems() => _items?.Clear();

    /// <summary>
    /// The shape type of the zones this shape creates.
    /// </summary>
    public string ZoneType
    {
        get => _details?.ZoneType ?? DefaultZoneType;
        set => EnsureDetails().ZoneType = value;
    }

    /// <summary>
    /// The zones of the shape, in the order they were created.
    /// </summary>
    public IReadOnlyList<Shape> Zones => (IReadOnlyList<Shape>)_zones ?? [];

    /// <summary>
    /// Returns a zone, or <see langword="null"/> when nothing created it.
    /// </summary>
    public Shape GetZone(string name)
    {
        // A shape has a few zones, which is faster to search than to hash.
        if (_zones is not null)
        {
            foreach (var zone in _zones)
            {
                if (string.Equals(zone.Name, name, StringComparison.Ordinal))
                {
                    return zone;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Returns a zone to add shapes to it, creating it when it doesn't exist.
    /// </summary>
    public Shape GetOrAddZone(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);

        return GetZone(name) ?? AddZone(new Shape(ZoneType) { Name = name });
    }

    /// <summary>
    /// Uses a shape as a zone, identified by the name of the shape. It replaces the zone with the same name.
    /// </summary>
    /// <returns>The zone.</returns>
    public Shape AddZone(Shape zone)
    {
        ArgumentNullException.ThrowIfNull(zone);
        ArgumentException.ThrowIfNullOrEmpty(zone.Name);

        _zones ??= [];

        var index = _zones.FindIndex(existing => string.Equals(existing.Name, zone.Name, StringComparison.Ordinal));

        if (index >= 0)
        {
            _zones[index] = zone;
        }
        else
        {
            _zones.Add(zone);
        }

        return zone;
    }

    /// <summary>
    /// Whether a zone exists and has something to render.
    /// </summary>
    public bool HasZone(string name) => GetZone(name) is { IsEmpty: false };

    /// <summary>
    /// Whether any zone has something to render.
    /// </summary>
    /// <param name="excludedZones">The names of the zones to ignore.</param>
    public bool HasAnyZone(params ReadOnlySpan<string> excludedZones)
    {
        foreach (var zone in Zones)
        {
            if (!zone.IsEmpty && !excludedZones.Contains(zone.Name, StringComparer.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Removes a zone, for instance to render it somewhere else.
    /// </summary>
    /// <returns>The zone, or <see langword="null"/> when nothing created it.</returns>
    public Shape RemoveZone(string name)
    {
        var zone = GetZone(name);

        if (zone is not null)
        {
            _zones.Remove(zone);
        }

        return zone;
    }

    /// <summary>
    /// Removes all the zones.
    /// </summary>
    public void ClearZones() => _zones = null;

    /// <summary>
    /// Adds an alternate, with the highest priority.
    /// </summary>
    public Shape AddAlternate(string alternate)
    {
        _alternates = Alternates.Add(alternate);

        return this;
    }

    /// <summary>
    /// Adds alternates, with a higher priority than the existing ones.
    /// </summary>
    public Shape AddAlternates(AlternateSet alternates)
    {
        _alternates = Alternates.AddRange(alternates);

        return this;
    }

    /// <summary>
    /// Renders another shape type around this shape and its existing wrappers.
    /// </summary>
    public Shape AddWrapper(string wrapper)
    {
        _wrappers = Wrappers.Add(wrapper);

        return this;
    }

    /// <summary>
    /// Adds an action that runs when the shape is about to be rendered, for instance to load what its template needs.
    /// It runs once, and doesn't run when the rendered shape is found in the cache.
    /// </summary>
    public Shape OnDisplaying(Func<Shape, ValueTask> displaying)
    {
        ArgumentNullException.ThrowIfNull(displaying);

        (EnsureDetails().Displaying ??= []).Add(displaying);

        return this;
    }

    // The handlers are shared with the driver result that defines them, which is used once.
    internal void OnDisplaying(List<Func<Shape, ValueTask>> displaying)
    {
        var details = EnsureDetails();

        if (details.Displaying is null)
        {
            details.Displaying = displaying;
        }
        else
        {
            details.Displaying.AddRange(displaying);
        }
    }

    /// <summary>
    /// Returns the model as a type, which is how templates and event handlers read it.
    /// </summary>
    /// <remarks>
    /// The model of a shape created from arguments, by the <c>shape</c> tag helper or a Liquid tag, is created from
    /// them the first time it is read.
    /// </remarks>
    /// <typeparam name="TModel">The type of the model, or <see cref="Shape"/> to get the shape itself.</typeparam>
    /// <exception cref="InvalidOperationException">The model has another type.</exception>
    public TModel GetModel<TModel>()
    {
        if (Model is TModel model)
        {
            return model;
        }

        if (typeof(TModel) == typeof(Shape))
        {
            return (TModel)(object)this;
        }

        if (Model is ShapeArguments arguments)
        {
            model = arguments.CreateModel<TModel>();
            Arguments = arguments;
            Model = model;

            return model;
        }

        if (Model is null && default(TModel) is null)
        {
            return default;
        }

        throw new InvalidOperationException(
            $"The model of the shape '{Type}' is of type '{Model?.GetType()}', but '{typeof(TModel)}' is expected.");
    }

    /// <summary>
    /// Creates a copy that renders the same model, items and zones as another shape type, without the alternates, the
    /// wrappers and the cache settings of this shape.
    /// </summary>
    public Shape WithType(string type)
    {
        ArgumentException.ThrowIfNullOrEmpty(type);

        var shape = (Shape)MemberwiseClone();

        shape.Type = type;
        shape.Content = null;
        shape._alternates = null;
        shape._wrappers = null;
        shape._details = _details?.WithoutRendering();

        return shape;
    }

    /// <summary>
    /// Creates the HTML element of the shape, with its id, classes and attributes.
    /// </summary>
    /// <param name="defaultTagName">The name of the element when <see cref="TagName"/> is not set.</param>
    public TagBuilder GetTagBuilder(string defaultTagName = "span")
    {
        var tagBuilder = new TagBuilder(string.IsNullOrEmpty(TagName) ? defaultTagName : TagName);

        if (_details is not null)
        {
            if (_details.Attributes is { Count: > 0 } attributes)
            {
                tagBuilder.MergeAttributes(attributes, replaceExisting: false);
            }

            if (_details.Classes is { Count: > 0 } classes)
            {
                // Faster than AddCssClass which will do twice as many concatenations as classes.
                tagBuilder.Attributes["class"] = string.Join(' ', classes);
            }

            if (!string.IsNullOrWhiteSpace(_details.Id))
            {
                tagBuilder.Attributes["id"] = _details.Id;
            }
        }

        return tagBuilder;
    }

    /// <summary>
    /// Whether the displaying handlers of the shape ran, or are running.
    /// </summary>
    internal bool IsDisplaying { get; set; }

    internal List<Func<Shape, ValueTask>> DisplayingHandlers => _details?.Displaying;

    private Details EnsureDetails() => _details ??= new Details();

    /// <summary>
    /// The settings that most shapes don't use, kept apart so that a shape stays small.
    /// </summary>
    private sealed class Details
    {
        public GroupingMetadata Tab;
        public GroupingMetadata Card;
        public GroupingMetadata Column;
        public string PlacementSource;
        public string Id;
        public string TagName;
        public string ZoneType;
        public List<string> Classes;
        public Dictionary<string, string> Attributes;
        public ShapeArguments Arguments;
        public IHtmlContent ChildContent;
        public CacheContext CacheContext;
        public List<Func<Shape, ValueTask>> Displaying;

        public Details WithoutRendering()
        {
            var details = (Details)MemberwiseClone();

            details.ChildContent = null;
            details.CacheContext = null;
            details.Displaying = null;

            return details;
        }
    }
}
