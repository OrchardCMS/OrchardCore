using OrchardCore.DisplayManagement.Views;

namespace OrchardCore.DisplayManagement.Handlers;

/// <summary>
/// The base class of the drivers, with the methods that describe the shapes they add.
/// </summary>
/// <remarks>
/// The shapes, and their models, are only created when the placement doesn't hide them.
/// </remarks>
public class DisplayDriverBase
{
    protected string Prefix { get; set; } = string.Empty;

    /// <summary>
    /// Creates a new shape with a new model. The type of the shape is the name of the type of the model.
    /// </summary>
    public ShapeResult Initialize<TModel>() where TModel : class, new()
        => Initialize<TModel>(typeof(TModel).Name);

    /// <summary>
    /// Creates a new shape with a new model.
    /// </summary>
    public ShapeResult Initialize<TModel>(string shapeType) where TModel : class, new()
        => Factory(shapeType, static (shapeType, _) => ValueTask.FromResult(new Shape(shapeType, new TModel())), (object)null);

    /// <summary>
    /// Creates a new shape with a model that is initialized. The type of the shape is the name of the type of the
    /// model.
    /// </summary>
    public ShapeResult Initialize<TModel>(Action<TModel> initialize) where TModel : class, new()
        => Initialize(typeof(TModel).Name, initialize);

    /// <summary>
    /// Creates a new shape with a model that is initialized.
    /// </summary>
    public ShapeResult Initialize<TModel>(string shapeType, Action<TModel> initialize) where TModel : class, new()
        => Initialize<TModel, Action<TModel>>(shapeType, static (model, initialize) => initialize(model), initialize);

    /// <summary>
    /// Creates a new shape with a model that is initialized. The type of the shape is the name of the type of the
    /// model.
    /// </summary>
    public ShapeResult Initialize<TModel>(Func<TModel, ValueTask> initializeAsync) where TModel : class, new()
        => Initialize(typeof(TModel).Name, initializeAsync);

    /// <summary>
    /// Creates a new shape with a model that is initialized.
    /// </summary>
    public ShapeResult Initialize<TModel>(string shapeType, Func<TModel, ValueTask> initializeAsync) where TModel : class, new()
        => Initialize<TModel, Func<TModel, ValueTask>>(shapeType, static (model, initialize) => initialize(model), initializeAsync);

    /// <inheritdoc cref="Initialize{TModel, TState}(string, Func{TModel, TState, ValueTask}, TState)" />
    public ShapeResult Initialize<TModel, TState>(Action<TModel, TState> initialize, TState state) where TModel : class, new()
        => Initialize(typeof(TModel).Name, initialize, state);

    /// <inheritdoc cref="Initialize{TModel, TState}(string, Func{TModel, TState, ValueTask}, TState)" />
    public ShapeResult Initialize<TModel, TState>(string shapeType, Action<TModel, TState> initialize, TState state) where TModel : class, new()
        => Factory(shapeType, static (shapeType, state) =>
        {
            var model = new TModel();
            state.Initialize(model, state.State);

            return ValueTask.FromResult(new Shape(shapeType, model));
        }, (Initialize: initialize, State: state));

    /// <inheritdoc cref="Initialize{TModel, TState}(string, Func{TModel, TState, ValueTask}, TState)" />
    public ShapeResult Initialize<TModel, TState>(Func<TModel, TState, ValueTask> initializeAsync, TState state) where TModel : class, new()
        => Initialize(typeof(TModel).Name, initializeAsync, state);

    /// <summary>
    /// Creates a new shape with a model that is initialized with the provided state, which avoids a closure.
    /// </summary>
    /// <typeparam name="TModel">The type of the model.</typeparam>
    /// <typeparam name="TState">The type of the state given to the initializer.</typeparam>
    /// <param name="shapeType">The type of the shape.</param>
    /// <param name="initializeAsync">Initializes the model. It only runs when the shape is placed.</param>
    /// <param name="state">The state given to the initializer.</param>
    public ShapeResult Initialize<TModel, TState>(string shapeType, Func<TModel, TState, ValueTask> initializeAsync, TState state) where TModel : class, new()
        => Factory(shapeType, static (shapeType, state) =>
        {
            var model = new TModel();
            var task = state.Initialize(model, state.State);

            return task.IsCompletedSuccessfully
                ? ValueTask.FromResult(new Shape(shapeType, model))
                : AwaitedAsync(task, shapeType, model);
        }, (Initialize: initializeAsync, State: state));

    /// <inheritdoc cref="Initialize{TModel, TState}(string, Func{TModel, TState, ValueTask}, TState)" />
    public ShapeResult Initialize<TModel, TState1, TState2>(Action<TModel, TState1, TState2> initialize, TState1 state1, TState2 state2) where TModel : class, new()
        => Initialize(typeof(TModel).Name, initialize, state1, state2);

    /// <inheritdoc cref="Initialize{TModel, TState}(string, Func{TModel, TState, ValueTask}, TState)" />
    public ShapeResult Initialize<TModel, TState1, TState2>(string shapeType, Action<TModel, TState1, TState2> initialize, TState1 state1, TState2 state2) where TModel : class, new()
        => Initialize<TModel, (Action<TModel, TState1, TState2> initialize, TState1 state1, TState2 state2)>(
            shapeType,
            static (model, state) => state.initialize(model, state.state1, state.state2),
            (initialize, state1, state2));

    /// <inheritdoc cref="Initialize{TModel, TState}(string, Func{TModel, TState, ValueTask}, TState)" />
    public ShapeResult Initialize<TModel, TState1, TState2>(Func<TModel, TState1, TState2, ValueTask> initializeAsync, TState1 state1, TState2 state2) where TModel : class, new()
        => Initialize(typeof(TModel).Name, initializeAsync, state1, state2);

    /// <inheritdoc cref="Initialize{TModel, TState}(string, Func{TModel, TState, ValueTask}, TState)" />
    public ShapeResult Initialize<TModel, TState1, TState2>(string shapeType, Func<TModel, TState1, TState2, ValueTask> initializeAsync, TState1 state1, TState2 state2) where TModel : class, new()
        => Initialize<TModel, (Func<TModel, TState1, TState2, ValueTask> initializeAsync, TState1 state1, TState2 state2)>(
            shapeType,
            static (model, state) => state.initializeAsync(model, state.state1, state.state2),
            (initializeAsync, state1, state2));

    /// <inheritdoc cref="Initialize{TModel, TState}(string, Func{TModel, TState, ValueTask}, TState)" />
    public ShapeResult Initialize<TModel, TState1, TState2, TState3>(Action<TModel, TState1, TState2, TState3> initialize, TState1 state1, TState2 state2, TState3 state3) where TModel : class, new()
        => Initialize(typeof(TModel).Name, initialize, state1, state2, state3);

    /// <inheritdoc cref="Initialize{TModel, TState}(string, Func{TModel, TState, ValueTask}, TState)" />
    public ShapeResult Initialize<TModel, TState1, TState2, TState3>(string shapeType, Action<TModel, TState1, TState2, TState3> initialize, TState1 state1, TState2 state2, TState3 state3) where TModel : class, new()
        => Initialize<TModel, (Action<TModel, TState1, TState2, TState3> initialize, TState1 state1, TState2 state2, TState3 state3)>(
            shapeType,
            static (model, state) => state.initialize(model, state.state1, state.state2, state.state3),
            (initialize, state1, state2, state3));

    /// <inheritdoc cref="Initialize{TModel, TState}(string, Func{TModel, TState, ValueTask}, TState)" />
    public ShapeResult Initialize<TModel, TState1, TState2, TState3>(Func<TModel, TState1, TState2, TState3, ValueTask> initializeAsync, TState1 state1, TState2 state2, TState3 state3) where TModel : class, new()
        => Initialize(typeof(TModel).Name, initializeAsync, state1, state2, state3);

    /// <inheritdoc cref="Initialize{TModel, TState}(string, Func{TModel, TState, ValueTask}, TState)" />
    public ShapeResult Initialize<TModel, TState1, TState2, TState3>(string shapeType, Func<TModel, TState1, TState2, TState3, ValueTask> initializeAsync, TState1 state1, TState2 state2, TState3 state3) where TModel : class, new()
        => Initialize<TModel, (Func<TModel, TState1, TState2, TState3, ValueTask> initializeAsync, TState1 state1, TState2 state2, TState3 state3)>(
            shapeType,
            static (model, state) => state.initializeAsync(model, state.state1, state.state2, state.state3),
            (initializeAsync, state1, state2, state3));

    /// <inheritdoc cref="Initialize{TModel, TState}(string, Func{TModel, TState, ValueTask}, TState)" />
    public ShapeResult Initialize<TModel, TState1, TState2, TState3, TState4>(Action<TModel, TState1, TState2, TState3, TState4> initialize, TState1 state1, TState2 state2, TState3 state3, TState4 state4) where TModel : class, new()
        => Initialize(typeof(TModel).Name, initialize, state1, state2, state3, state4);

    /// <inheritdoc cref="Initialize{TModel, TState}(string, Func{TModel, TState, ValueTask}, TState)" />
    public ShapeResult Initialize<TModel, TState1, TState2, TState3, TState4>(string shapeType, Action<TModel, TState1, TState2, TState3, TState4> initialize, TState1 state1, TState2 state2, TState3 state3, TState4 state4) where TModel : class, new()
        => Initialize<TModel, (Action<TModel, TState1, TState2, TState3, TState4> initialize, TState1 state1, TState2 state2, TState3 state3, TState4 state4)>(
            shapeType,
            static (model, state) => state.initialize(model, state.state1, state.state2, state.state3, state.state4),
            (initialize, state1, state2, state3, state4));

    /// <inheritdoc cref="Initialize{TModel, TState}(string, Func{TModel, TState, ValueTask}, TState)" />
    public ShapeResult Initialize<TModel, TState1, TState2, TState3, TState4>(Func<TModel, TState1, TState2, TState3, TState4, ValueTask> initializeAsync, TState1 state1, TState2 state2, TState3 state3, TState4 state4) where TModel : class, new()
        => Initialize(typeof(TModel).Name, initializeAsync, state1, state2, state3, state4);

    /// <inheritdoc cref="Initialize{TModel, TState}(string, Func{TModel, TState, ValueTask}, TState)" />
    public ShapeResult Initialize<TModel, TState1, TState2, TState3, TState4>(string shapeType, Func<TModel, TState1, TState2, TState3, TState4, ValueTask> initializeAsync, TState1 state1, TState2 state2, TState3 state3, TState4 state4) where TModel : class, new()
        => Initialize<TModel, (Func<TModel, TState1, TState2, TState3, TState4, ValueTask> initializeAsync, TState1 state1, TState2 state2, TState3 state3, TState4 state4)>(
            shapeType,
            static (model, state) => state.initializeAsync(model, state.state1, state.state2, state.state3, state.state4),
            (initializeAsync, state1, state2, state3, state4));

    /// <inheritdoc cref="Initialize{TModel, TState}(string, Func{TModel, TState, ValueTask}, TState)" />
    public ShapeResult Initialize<TModel, TState1, TState2, TState3, TState4, TState5>(Action<TModel, TState1, TState2, TState3, TState4, TState5> initialize, TState1 state1, TState2 state2, TState3 state3, TState4 state4, TState5 state5) where TModel : class, new()
        => Initialize(typeof(TModel).Name, initialize, state1, state2, state3, state4, state5);

    /// <inheritdoc cref="Initialize{TModel, TState}(string, Func{TModel, TState, ValueTask}, TState)" />
    public ShapeResult Initialize<TModel, TState1, TState2, TState3, TState4, TState5>(string shapeType, Action<TModel, TState1, TState2, TState3, TState4, TState5> initialize, TState1 state1, TState2 state2, TState3 state3, TState4 state4, TState5 state5) where TModel : class, new()
        => Initialize<TModel, (Action<TModel, TState1, TState2, TState3, TState4, TState5> initialize, TState1 state1, TState2 state2, TState3 state3, TState4 state4, TState5 state5)>(
            shapeType,
            static (model, state) => state.initialize(model, state.state1, state.state2, state.state3, state.state4, state.state5),
            (initialize, state1, state2, state3, state4, state5));

    /// <inheritdoc cref="Initialize{TModel, TState}(string, Func{TModel, TState, ValueTask}, TState)" />
    public ShapeResult Initialize<TModel, TState1, TState2, TState3, TState4, TState5>(Func<TModel, TState1, TState2, TState3, TState4, TState5, ValueTask> initializeAsync, TState1 state1, TState2 state2, TState3 state3, TState4 state4, TState5 state5) where TModel : class, new()
        => Initialize(typeof(TModel).Name, initializeAsync, state1, state2, state3, state4, state5);

    /// <inheritdoc cref="Initialize{TModel, TState}(string, Func{TModel, TState, ValueTask}, TState)" />
    public ShapeResult Initialize<TModel, TState1, TState2, TState3, TState4, TState5>(string shapeType, Func<TModel, TState1, TState2, TState3, TState4, TState5, ValueTask> initializeAsync, TState1 state1, TState2 state2, TState3 state3, TState4 state4, TState5 state5) where TModel : class, new()
        => Initialize<TModel, (Func<TModel, TState1, TState2, TState3, TState4, TState5, ValueTask> initializeAsync, TState1 state1, TState2 state2, TState3 state3, TState4 state4, TState5 state5)>(
            shapeType,
            static (model, state) => state.initializeAsync(model, state.state1, state.state2, state.state3, state.state4, state.state5),
            (initializeAsync, state1, state2, state3, state4, state5));

    /// <summary>
    /// Creates a new shape with an existing model.
    /// </summary>
    /// <param name="shapeType">The type of the shape.</param>
    /// <param name="model">The model given to the template of the shape.</param>
    public ShapeResult View(string shapeType, object model = null)
        => Factory(shapeType, static (shapeType, model) => ValueTask.FromResult(new Shape(shapeType, model)), model);

    /// <summary>
    /// Creates a new shape with a delegate.
    /// </summary>
    /// <param name="shapeType">The type of the shape, which is used to find its placement.</param>
    /// <param name="shapeBuilder">Creates the shape, or returns <see langword="null"/> to not display anything.</param>
    public ShapeResult Factory(string shapeType, Func<Shape> shapeBuilder)
        => Factory(shapeType, static (_, shapeBuilder) => ValueTask.FromResult(shapeBuilder()), shapeBuilder);

    /// <summary>
    /// Creates a new shape with an asynchronous delegate.
    /// </summary>
    /// <inheritdoc cref="Factory(string, Func{Shape})" />
    public ShapeResult Factory(string shapeType, Func<ValueTask<Shape>> shapeBuilder)
        => Factory(shapeType, static (_, shapeBuilder) => shapeBuilder(), shapeBuilder);

    /// <summary>
    /// Creates a new shape with a delegate and the provided state, which avoids a closure. All the shapes of the driver
    /// are created by this method, override it to customize them.
    /// </summary>
    /// <typeparam name="TState">The type of the state given to the delegate.</typeparam>
    /// <param name="shapeType">The type of the shape, which is used to find its placement.</param>
    /// <param name="shapeBuilder">
    /// Creates the shape from its type and the state, or returns <see langword="null"/> to not display anything.
    /// </param>
    /// <param name="state">The state given to the delegate.</param>
    public virtual ShapeResult Factory<TState>(string shapeType, Func<string, TState, ValueTask<Shape>> shapeBuilder, TState state)
        => ShapeResult.Create(shapeType, shapeBuilder, state).Prefix(Prefix);

    public static CombinedResult Combine(params IDisplayResult[] results)
        => new(results);

    public static Task<IDisplayResult> CombineAsync(params IDisplayResult[] results)
        => Task.FromResult<IDisplayResult>(new CombinedResult(results));

    public static CombinedResult Combine(IEnumerable<IDisplayResult> results)
        => new(results);

    public static Task<IDisplayResult> CombineAsync(IEnumerable<IDisplayResult> results)
        => Task.FromResult<IDisplayResult>(new CombinedResult(results));

    private static async ValueTask<Shape> AwaitedAsync(ValueTask task, string shapeType, object model)
    {
        await task;

        return new Shape(shapeType, model);
    }
}
