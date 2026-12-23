using Microsoft.Extensions.Primitives;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.Environment.Cache;

namespace OrchardCore.DisplayManagement.Views;

#nullable enable

/// <summary>
/// A shape added by a driver, which is only created when its placement doesn't hide it.
/// </summary>
public class ShapeResult : IDisplayResult
{
    private protected readonly string ShapeType;
    private readonly Func<IBuildShapeContext, ValueTask<Shape?>>? _shapeBuilder;

    private PlacementInfo? _defaultLocation;
    private string? _name;
    private string? _differentiator;
    private string? _prefix;
    private string? _cacheId;
    private StringValues _groupIds;
    private Dictionary<string, PlacementInfo?>? _otherLocations;
    private string? _firstDisplayType;
    private PlacementInfo? _firstLocation;
    private string? _secondDisplayType;
    private PlacementInfo? _secondLocation;

    private Action<CacheContext>? _cache;
    private AlternateSet? _alternates;
    private List<Func<Shape, ValueTask>>? _displaying;
    private Func<object?, object?, Task<bool>>? _renderPredicateInvoker;
    private object? _renderPredicateDelegate;
    private object? _renderPredicateState;

    /// <summary>
    /// Creates a new instance of <see cref="ShapeResult"/>.
    /// </summary>
    /// <param name="shapeType">The type of the shape, which is used to find its placement before it is created.</param>
    /// <param name="shapeBuilder">
    /// Creates the shape, or returns <see langword="null"/> to not display anything.
    /// </param>
    public ShapeResult(string shapeType, Func<IBuildShapeContext, ValueTask<Shape?>> shapeBuilder)
        : this(shapeType)
    {
        ArgumentNullException.ThrowIfNull(shapeBuilder);

        _shapeBuilder = shapeBuilder;
    }

    private protected ShapeResult(string shapeType)
    {
        ArgumentException.ThrowIfNullOrEmpty(shapeType);

        ShapeType = shapeType;
    }

    /// <summary>
    /// Creates a new <see cref="ShapeResult"/> with a delegate and the provided state, which avoids a closure.
    /// </summary>
    /// <param name="shapeType">The type of the shape, which is used to find its placement before it is created.</param>
    /// <param name="shapeBuilder">
    /// Creates the shape from its type and the state, or returns <see langword="null"/> to not display anything.
    /// </param>
    /// <param name="state">The state given to the delegate.</param>
    public static ShapeResult Create<TState>(string shapeType, Func<string, TState, ValueTask<Shape?>> shapeBuilder, TState state)
        => new ShapeResult<TState>(shapeType, shapeBuilder, state);

    public Task ApplyAsync(BuildDisplayContext context)
    {
        return ApplyImplementationAsync(context, context.DisplayType);
    }

    public Task ApplyAsync(BuildEditorContext context)
    {
        return ApplyImplementationAsync(context, "Edit");
    }

    /// <summary>
    /// Sets the prefix of the form elements rendered in the shape.
    /// </summary>
    /// <remarks>
    /// The goal is to isolate each shape when edited together.
    /// </remarks>
    public ShapeResult Prefix(string prefix)
    {
        _prefix = prefix;
        return this;
    }

    /// <summary>
    /// Sets the default location of the shape when no specific placement applies.
    /// </summary>
    public ShapeResult Location(string location)
    {
        _defaultLocation = PlacementInfo.FromLocation(location);
        return this;
    }

    /// <summary>
    /// Sets the default location of the shape using a fluent builder.
    /// </summary>
    /// <example>
    /// <code>
    /// .Location(l => l.Zone("Content", "5").Tab("Settings", "1"))
    /// </code>
    /// </example>
    public ShapeResult Location(Action<PlacementLocationBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        var builder = new PlacementLocationBuilder();
        configure(builder);
        _defaultLocation = builder.Build();
        return this;
    }

    /// <summary>
    /// Sets the location to use for a matching display type.
    /// </summary>
    public ShapeResult Location(string displayType, string location)
        => Location(displayType, PlacementInfo.FromLocation(location));

    /// <summary>
    /// Sets the location to use for a matching display type.
    /// </summary>
    public ShapeResult Location(string displayType, PlacementInfo location)
    {
        if (_otherLocations != null)
        {
            _otherLocations[displayType] = location;
        }
        else if (_firstDisplayType == null)
        {
            _firstDisplayType = displayType;
            _firstLocation = location;
        }
        else if (_secondDisplayType == null)
        {
            _secondDisplayType = displayType;
            _secondLocation = location;
        }
        else
        {
            _otherLocations = new Dictionary<string, PlacementInfo?>(4)
            {
                [_firstDisplayType] = _firstLocation,
                [_secondDisplayType] = _secondLocation,
                [displayType] = location,
            };
            _firstDisplayType = null;
            _firstLocation = null;
            _secondDisplayType = null;
            _secondLocation = null;
        }

        return this;
    }

    /// <summary>
    /// Sets the location to use for a matching display type using a fluent builder.
    /// </summary>
    /// <example>
    /// <code>
    /// .Location("Summary", l => l.Zone("Content", "1"))
    /// </code>
    /// </example>
    public ShapeResult Location(string displayType, Action<PlacementLocationBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        var builder = new PlacementLocationBuilder();
        configure(builder);
        Location(displayType, builder.Build());
        return this;
    }

    /// <summary>
    /// Adds alternates to the shape, with a higher priority than the ones of its placement.
    /// </summary>
    public ShapeResult Alternates(AlternateSet alternates)
    {
        ArgumentNullException.ThrowIfNull(alternates);

        _alternates = _alternates is null ? alternates : _alternates.AddRange(alternates);

        return this;
    }

    /// <summary>
    /// Adds a delegate that is executed when the shape is about to be rendered, before its template is selected, for
    /// instance to add alternates. It isn't executed when the rendered shape is found in the cache.
    /// </summary>
    public ShapeResult Displaying(Action<Shape> displaying)
    {
        ArgumentNullException.ThrowIfNull(displaying);

        return Displaying(shape =>
        {
            displaying(shape);

            return ValueTask.CompletedTask;
        });
    }

    /// <summary>
    /// Adds an asynchronous delegate that is executed when the shape is about to be rendered, before its template is
    /// selected. It isn't executed when the rendered shape is found in the cache.
    /// </summary>
    public ShapeResult Displaying(Func<Shape, ValueTask> displaying)
    {
        ArgumentNullException.ThrowIfNull(displaying);

        (_displaying ??= []).Add(displaying);

        return this;
    }

    /// <summary>
    /// Adds an asynchronous delegate that completes the model of the shape when it is about to be rendered, for
    /// instance to load data that isn't needed when the rendered shape is found in the cache.
    /// </summary>
    public ShapeResult Displaying<TModel>(Func<TModel, ValueTask> displaying)
    {
        ArgumentNullException.ThrowIfNull(displaying);

        return Displaying(shape => displaying(shape.GetModel<TModel>()));
    }

    /// <summary>
    /// Sets the shape name regardless its 'Differentiator'.
    /// </summary>
    public ShapeResult Name(string name)
    {
        _name = name;
        return this;
    }

    /// <summary>
    /// Sets a discriminator that is used to find the location of the shape when two shapes of the same type are displayed.
    /// </summary>
    public ShapeResult Differentiator(string differentiator)
    {
        _differentiator = differentiator;
        return this;
    }

    /// <summary>
    /// Adds the specified group identifier to the current shape result and returns the updated result.
    /// </summary>
    /// <param name="groupId">The group identifier to add.</param>
    /// <returns>
    /// The current <see cref="ShapeResult"/> instance with the specified group identifier added to its list of group identifiers.
    /// </returns>
    public ShapeResult OnGroup(string groupId)
    {
        _groupIds = StringValues.Concat(_groupIds, groupId);

        return this;
    }

    /// <summary>
    /// Sets the group identifiers the shape will be rendered in.
    /// </summary>
    /// <param name="groupIds"></param>
    /// <returns></returns>
    public ShapeResult OnGroup(params string[] groupIds)
    {
        ArgumentNullException.ThrowIfNull(groupIds);

        _groupIds = StringValues.Concat(_groupIds, groupIds);

        return this;
    }

    /// <summary>
    /// Sets the caching properties of the shape to render.
    /// </summary>
    public ShapeResult Cache(string cacheId, Action<CacheContext>? cache = null)
    {
        _cacheId = cacheId;
        _cache = cache;
        return this;
    }

    /// <summary>
    /// Sets a condition that must return true for the shape to render.
    /// The condition is only evaluated if the shape has been placed.
    /// </summary>
    public ShapeResult RenderWhen(Func<Task<bool>> renderPredicateAsync)
    {
        ArgumentNullException.ThrowIfNull(renderPredicateAsync);

        _renderPredicateInvoker = static (renderPredicate, _) => ((Func<Task<bool>>)renderPredicate!)();
        _renderPredicateDelegate = renderPredicateAsync;
        _renderPredicateState = null;

        return this;
    }

    /// <summary>
    /// Sets a condition that must return true for the shape to render.
    /// The condition is only evaluated if the shape has been placed.
    /// </summary>
    public ShapeResult RenderWhen(Func<object?, Task<bool>> renderPredicateAsync, object? state)
    {
        ArgumentNullException.ThrowIfNull(renderPredicateAsync);

        _renderPredicateInvoker = static (renderPredicate, state) => ((Func<object?, Task<bool>>)renderPredicate!)(state);
        _renderPredicateDelegate = renderPredicateAsync;
        _renderPredicateState = state;

        return this;
    }

    /// <summary>
    /// Sets a condition that must return true for the shape to render.
    /// The condition is only evaluated if the shape has been placed.
    /// </summary>
    public ShapeResult RenderWhen<TState>(Func<TState, Task<bool>> renderPredicateAsync, TState state)
    {
        ArgumentNullException.ThrowIfNull(renderPredicateAsync);

        _renderPredicateInvoker = static (renderPredicate, state) => ((Func<TState, Task<bool>>)renderPredicate!)((TState)state!);
        _renderPredicateDelegate = renderPredicateAsync;
        _renderPredicateState = state;

        return this;
    }

    /// <summary>
    /// The shape, once it is created.
    /// </summary>
    public Shape? Shape { get; private set; }

    private protected virtual ValueTask<Shape?> BuildShapeAsync(IBuildShapeContext context) => _shapeBuilder!(context);

    private Task ApplyImplementationAsync(BuildShapeContext context, string displayType)
    {
        // If no location is set from the driver, use the one from the context.
        if (_defaultLocation is null && !string.IsNullOrEmpty(context.DefaultZone))
        {
            _defaultLocation = PlacementInfo.FromLocation(context.DefaultZone);
        }

        // Look into specific implementations of placements (like placement.json files and IShapePlacementProviders).
        var placement = context.FindPlacement(ShapeType, _differentiator, displayType, context);

        // Look for mapped display type locations.
        if (_otherLocations != null)
        {
            if (_otherLocations.TryGetValue(displayType, out var displayTypePlacement))
            {
                _defaultLocation = displayTypePlacement;
            }
        }
        else if (_firstDisplayType != null)
        {
            if (string.Equals(_firstDisplayType, displayType, StringComparison.Ordinal))
            {
                _defaultLocation = _firstLocation;
            }
            else if (_secondDisplayType != null && string.Equals(_secondDisplayType, displayType, StringComparison.Ordinal))
            {
                _defaultLocation = _secondLocation;
            }
        }

        // If no placement is found, use the default location.
        if (placement == null)
        {
            placement = _defaultLocation;

            // Only create a new instance if we need to add default position.
            if (placement != null && context.DefaultPosition != null)
            {
                // Pass null for defaults since we're not changing the location, only updating DefaultPosition.
                placement = placement.WithDefaults(null, context.DefaultPosition);
            }
            else if (placement == null)
            {
                // If no default location is specified, use an empty placement to avoid null checks later on.
                // No need to set the default position, as it will be ignored when the location is not specified.
                placement = PlacementInfo.Empty;
            }
        }
        else
        {
            // Use the WithDefaults method to merge defaults from _defaultLocation.
            placement = placement.WithDefaults(_defaultLocation, context.DefaultPosition);
        }

        // If the placement should be hidden, then stop rendering execution.
        if (placement.IsHidden())
        {
            return Task.CompletedTask;
        }

        // Parse group placement.
        var groupId = placement.Group;

        // Apply group constraints from placement
        if (!string.IsNullOrEmpty(groupId))
        {
            OnGroup(groupId);
        }

        var hasGroupConstraints = !StringValues.IsNullOrEmpty(_groupIds);

        // If no specific group is requested, use "" as it represents "any group" when applied on a shape.
        // This allows to render shapes when no shape constraints are set and also on specific groups.
        var requestedGroup = context.GroupId ?? string.Empty;

        // If the shape's group doesn't match the currently rendered one, return.
        if (hasGroupConstraints && !_groupIds.Contains(requestedGroup, StringComparer.OrdinalIgnoreCase))
        {
            return Task.CompletedTask;
        }

        // If we try to render the shape without a group, but we require one, don't render it
        if (!hasGroupConstraints && !string.IsNullOrEmpty(context.GroupId))
        {
            return Task.CompletedTask;
        }

        // If a condition has been applied to this result evaluate it only if the shape has been placed.
        if (_renderPredicateInvoker != null)
        {
            var renderPredicateTask = _renderPredicateInvoker(_renderPredicateDelegate, _renderPredicateState);

            if (!renderPredicateTask.IsCompletedSuccessfully)
            {
                return AwaitedPredicateAsync(renderPredicateTask, context, displayType, placement);
            }

            if (!renderPredicateTask.Result)
            {
                return Task.CompletedTask;
            }
        }

        return BuildAndAddShapeAsync(context, displayType, placement);
    }

    private async Task AwaitedPredicateAsync(Task<bool> renderPredicateTask, BuildShapeContext context, string displayType, PlacementInfo placement)
    {
        if (await renderPredicateTask)
        {
            await BuildAndAddShapeAsync(context, displayType, placement);
        }
    }

    private Task BuildAndAddShapeAsync(BuildShapeContext context, string displayType, PlacementInfo placement)
    {
        var task = BuildShapeAsync(context);

        if (task.IsCompletedSuccessfully)
        {
            AddShape(task.Result, context, displayType, placement);

            return Task.CompletedTask;
        }

        return AwaitedAsync(task, context, displayType, placement);

        async Task AwaitedAsync(ValueTask<Shape?> task, BuildShapeContext context, string displayType, PlacementInfo placement)
            => AddShape(await task, context, displayType, placement);
    }

    private void AddShape(Shape? shape, BuildShapeContext context, string displayType, PlacementInfo placement)
    {
        // The driver has nothing to display.
        if (shape is null)
        {
            return;
        }

        Shape = shape;

        shape.Prefix = _prefix;
        shape.Name = _name ?? _differentiator ?? ShapeType;
        shape.Differentiator = _differentiator ?? ShapeType;
        shape.DisplayType = displayType;

        if (placement.Source is not null)
        {
            shape.PlacementSource = placement.Source;
        }

        if (placement.Tab.HasValue)
        {
            shape.Tab = placement.Tab;
        }

        if (placement.Card.HasValue)
        {
            shape.Card = placement.Card;
        }

        if (placement.Column.HasValue)
        {
            shape.Column = placement.Column;
        }

        if (_displaying is not null)
        {
            shape.OnDisplaying(_displaying);
        }

        if (!string.IsNullOrEmpty(_cacheId) && _cache is not null)
        {
            _cache(shape.Cache(_cacheId));
        }

        // If a specific shape is provided, remove all previous alternates and wrappers.
        if (!string.IsNullOrEmpty(placement.ShapeType))
        {
            shape.Type = placement.ShapeType;
            shape.Alternates = AlternateSet.Empty;
            shape.Wrappers = AlternateSet.Empty;
        }

        if (placement.Alternates is { Length: > 0 } alternates)
        {
            shape.AddAlternates([.. alternates]);
        }

        if (_alternates is not null)
        {
            shape.AddAlternates(_alternates);
        }

        if (placement.Wrappers is { Length: > 0 } wrappers)
        {
            shape.Wrappers = shape.Wrappers.AddRange([.. wrappers]);
        }

        var parent = placement.IsLayoutZone() ? context.Layout : context.Shape;

        if (parent is null)
        {
            return;
        }

        foreach (var zone in placement.Zones)
        {
            parent = parent.GetOrAddZone(zone);
        }

        parent.Add(shape, placement.Position);
    }
}

internal sealed class ShapeResult<TState> : ShapeResult
{
    private readonly Func<string, TState, ValueTask<Shape?>> _shapeBuilder;
    private readonly TState _state;

    public ShapeResult(string shapeType, Func<string, TState, ValueTask<Shape?>> shapeBuilder, TState state)
        : base(shapeType)
    {
        _shapeBuilder = shapeBuilder;
        _state = state;
    }

    private protected override ValueTask<Shape?> BuildShapeAsync(IBuildShapeContext context) => _shapeBuilder(ShapeType, _state);
}
