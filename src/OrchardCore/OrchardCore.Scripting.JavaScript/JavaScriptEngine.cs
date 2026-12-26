using Acornima.Ast;
using Jint;
using Jint.Constraints;
using Jint.Native;
using Jint.Runtime.Descriptors;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using JintOptions = Jint.Options;

namespace OrchardCore.Scripting.JavaScript;

/// <summary>
/// Evaluates JavaScript with Jint.
/// </summary>
/// <remarks>
/// <para>
/// Engines are reused between evaluations. A scope returns its engine to a pool when it is disposed, after
/// the engine's global bindings have been reset to the state they were captured in when it was built, so a
/// later evaluation starts from the same global surface a brand-new engine would have given it. Reuse also
/// keeps the engine's warm-up caches, which is where most of the saving comes from: the parsed form of a
/// script is already shared through <see cref="IMemoryCache"/>, but the interpreter state Jint builds while
/// running it is per engine and used to be thrown away after a single evaluation. That state remembers the
/// objects its call sites last saw, including a finished request's services, so the pool discards it once it
/// is a minute old and lets each script build it again on its next run.
/// </para>
/// <para>
/// <b>Reuse is confined to one tenant.</b> This service is registered per tenant, so the pool is too, and an
/// engine can only ever be handed to another evaluation of the tenant it was built for. That matters because
/// resetting the global bindings is not an isolation boundary: it does not undo what a script did to the
/// built-in prototypes, to <c>Symbol.for</c>, or to an object graph reachable from a global it left in
/// place. Scripts within a tenant are authored by its administrators and already run at one trust level —
/// this is the same trust level as before, not a wider one — but two tenants must never share an engine, and
/// nothing here lets them.
/// </para>
/// <para>
/// One consequence is worth knowing when writing a global method or a caller. The value an evaluation
/// returns must not depend on the engine still being in the state that produced it. <see cref="Evaluate"/>
/// converts its result to CLR values, which detaches objects, arrays and dates, but a script that returns a
/// <em>function</em> hands back a delegate bound to the engine. Invoking it after the scope has been
/// disposed runs it against whatever the engine has been reset — or re-rented — to.
/// </para>
/// </remarks>
public sealed class JavaScriptEngine : IScriptingEngine
{
    private static readonly MemoryCacheEntryOptions s_scriptCacheEntryOptions = new MemoryCacheEntryOptions()
        .SetSlidingExpiration(TimeSpan.FromMinutes(30))
        ;

    // The attributes Engine.SetValue(string, Delegate) gives a global, so that a lazily declared global is
    // indistinguishable from an eagerly set one once it is materialized.
    internal const PropertyFlag GlobalPropertyFlags = PropertyFlag.NonEnumerable;

    private readonly IMemoryCache _memoryCache;
    private readonly JintOptions _jintOptions;
    private readonly Dictionary<string, LazyGlobalMethod> _lazyGlobals;

    // Null when engine reuse is turned off, in which case every scope gets an engine of its own.
    private readonly JavaScriptEnginePool _pool;

    public JavaScriptEngine(
        IMemoryCache memoryCache,
        IOptions<JintOptions> jintOptions,
        IEnumerable<IGlobalMethodProvider> globalMethodProviders)
        : this(memoryCache, jintOptions, globalMethodProviders, engineOptions: null)
    {
    }

    public JavaScriptEngine(
        IMemoryCache memoryCache,
        IOptions<JintOptions> jintOptions,
        IEnumerable<IGlobalMethodProvider> globalMethodProviders,
        IOptions<JavaScriptEngineOptions> engineOptions)
    {
        _memoryCache = memoryCache;
        _jintOptions = jintOptions.Value;
        _jintOptions.ExperimentalFeatures |= ExperimentalFeature.TaskInterop;
        _lazyGlobals = RegisterLazyGlobals(_jintOptions, globalMethodProviders);

        var engineOptionsValue = engineOptions?.Value;
        var poolSize = engineOptionsValue?.EnginePoolSize ?? JavaScriptEngineOptions.DefaultEnginePoolSize;

        // This instance is resolved once per tenant, so the pool it holds is per tenant as well. Engines
        // must never be shared across tenants and this is the only thing that keeps them from being.
        _pool = poolSize > 0
            ? new JavaScriptEnginePool(_jintOptions, poolSize, engineOptionsValue?.TimeProvider ?? TimeProvider.System)
            : null;
    }

    public string Prefix => "js";

    /// <summary>
    /// Creates a scope backed by an engine, either reused from the tenant's pool or newly built.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The globals of the registered <see cref="IGlobalMethodProvider"/> instances are installed on every
    /// engine as lazy properties, whether or not <paramref name="methods"/> contains them. A lazy property
    /// only builds its delegate when a script actually reads the name, so the ones a script does not use
    /// cost nothing. Methods that are not registered by a provider, such as the ones a caller adds for a
    /// single evaluation, are installed on the engine itself — also lazily, and after the registered ones,
    /// so they still take precedence over a registered global of the same name.
    /// </para>
    /// <para>
    /// <b>Dispose the returned scope</b> when the evaluations that use it are done, and not before — an
    /// engine is single-threaded, and disposing releases it to the next evaluation. Disposing is what makes
    /// the engine reusable; a scope that is never disposed still behaves correctly, its engine is simply
    /// collected instead of reused.
    /// </para>
    /// </remarks>
    public IScriptingScope CreateScope(IEnumerable<GlobalMethod> methods, IServiceProvider serviceProvider, IFileProvider fileProvider, string basePath)
    {
        var pool = _pool;

        if (pool is null)
        {
            return new JavaScriptScope(new Engine(_jintOptions), serviceProvider, methods, _lazyGlobals, ownsEngine: true, pool: null, rental: null);
        }

        var rental = pool.Rent();

        try
        {
            return new JavaScriptScope(rental.Engine, serviceProvider, methods, _lazyGlobals, ownsEngine: true, pool, rental);
        }
        catch
        {
            // Reading the methods the caller supplied is the only thing that can fail here, and it can fail
            // having already declared some of them. Hand the engine back so that the reset removes them,
            // rather than leaking a half-configured engine that no scope owns.
            pool.Return(rental);

            throw;
        }
    }

    public object Evaluate(IScriptingScope scope, string script)
    {
        var jsScope = GetJavaScriptScope(scope);

        var result = jsScope.Engine.Evaluate(PrepareScript(script)).ToObject();

        return result;
    }

    /// <summary>
    /// Evaluates a script, observing <paramref name="cancellationToken"/> for the whole evaluation.
    /// </summary>
    /// <remarks>
    /// Jint's own <c>EvaluateAsync</c> observes the token only while awaiting promise settlement — the
    /// script is interpreted to completion first — so forwarding it there bounds an evaluation that awaits
    /// something and nothing at all for one that does not. A script that never yields is the case that
    /// matters, and it was the case the token did not cover.
    /// <para>
    /// The interpreter is bounded instead by the engine's <see cref="OperationDeadlineConstraint"/>, armed
    /// here with the token and disarmed in the <see langword="finally"/>. It is armed with
    /// <see cref="Timeout.InfiniteTimeSpan"/>, which is that constraint's cancellation-only shape: no time
    /// budget is introduced, because how long a script may run is a policy for the site to set through
    /// <c>IOptions&lt;Jint.Options&gt;</c> and not for this method to invent.
    /// </para>
    /// <para>
    /// Cancellation surfaces as <see cref="OperationCanceledException"/> carrying the token, the type the
    /// rest of a .NET call stack already filters on, rather than as a scripting error. A token cancelled
    /// before the call is observed before the script starts; one cancelled while the script is running is
    /// observed on the engine's amortized constraint cadence, so a runaway script is stopped within a
    /// bounded number of statements rather than at the exact statement the cancellation arrived. That
    /// cadence is what keeps the interpreter's tight-loop lane armed, and it is the same one the built-in
    /// <c>CancellationToken</c> and <c>TimeoutInterval</c> constraints are checked on.
    /// </para>
    /// </remarks>
    public async Task<object> EvaluateAsync(IScriptingScope scope, string script, CancellationToken cancellationToken = default)
    {
        // A token that is already cancelled means the work should not start, and saying so here is what
        // makes that deterministic: the constraint below is amortized, so it is consulted on a statement
        // cadence rather than at every statement, and a script small enough to finish inside that cadence
        // would otherwise run to completion.
        cancellationToken.ThrowIfCancellationRequested();

        var jsScope = GetJavaScriptScope(scope);
        var preparedScript = PrepareScript(script);

        // Find() walks the engine's constraints, so it is only worth asking when there is a token that can
        // actually be cancelled. CancellationToken.None never can, which is what every caller in this
        // repository passes today.
        var deadline = cancellationToken.CanBeCanceled
            ? jsScope.Engine.Constraints.Find<OperationDeadlineConstraint>()
            : null;

        if (deadline is null)
        {
            // Either there is nothing to observe, or a site has replaced the constraints this module
            // registers. Neither is a reason to fail the evaluation; it behaves as it did before.
            var unbounded = await jsScope.Engine.EvaluateAsync(preparedScript, cancellationToken);

            return unbounded.ToObject();
        }

        deadline.Begin(Timeout.InfiniteTimeSpan, cancellationToken);

        try
        {
            var result = await jsScope.Engine.EvaluateAsync(preparedScript, cancellationToken);

            return result.ToObject();
        }
        finally
        {
            // Awaited rather than returned, so the constraint is disarmed once the evaluation has actually
            // finished rather than once its Task exists. An engine that outlives this call - a scope held
            // for a whole request - must not carry a finished evaluation's token into the next one.
            deadline.End();
        }
    }

    private Prepared<Script> PrepareScript(string script)
        => _memoryCache.GetOrCreate(
            new PreparedScriptCacheKey(script),
            static entry => Engine.PrepareScript(((PreparedScriptCacheKey)entry.Key).Script),
            s_scriptCacheEntryOptions);

    private static JavaScriptScope GetJavaScriptScope(IScriptingScope scope)
    {
        if (scope is not JavaScriptScope jsScope)
        {
            throw new ArgumentException($"Expected a scope of type {nameof(JavaScriptScope)}", nameof(scope));
        }

        return jsScope;
    }

    /// <summary>
    /// Namespaces the prepared script entries stored in the shared <see cref="IMemoryCache"/>. Using a
    /// dedicated key type instead of the raw script text guarantees that a key registered by another
    /// component cannot be read back as a prepared script.
    /// </summary>
    private readonly record struct PreparedScriptCacheKey(string Script);

    /// <summary>
    /// Declares the globals of the registered method providers on the shared options, so that every engine
    /// built from them gets its own lazy property per global instead of a delegate that has to be created,
    /// reflected over and wrapped up front. The options replay the declarations for each engine, so a global
    /// is materialized at most once per engine, on the first read of its name.
    /// </summary>
    private static Dictionary<string, LazyGlobalMethod> RegisterLazyGlobals(JintOptions options, IEnumerable<IGlobalMethodProvider> globalMethodProviders)
    {
        var candidates = new Dictionary<string, GlobalMethod>(StringComparer.Ordinal);
        var ambiguous = new HashSet<string>(StringComparer.Ordinal);

        foreach (var method in globalMethodProviders.SelectMany(provider => provider.GetMethods()))
        {
            if (!candidates.TryAdd(method.Name, method))
            {
                // Several providers contribute a global with the same name. Which one wins depends on the
                // order they are declared in, so leave them all to the scope, which declares the methods it
                // is handed on its own engine in that order, the last one replacing the others.
                ambiguous.Add(method.Name);
            }
        }

        var lazyGlobals = new Dictionary<string, LazyGlobalMethod>(candidates.Count, StringComparer.Ordinal);

        foreach (var (name, method) in candidates)
        {
            // A method named 'x' with an asynchronous variant and a method named 'xAsync' would both claim
            // the 'xAsync' global; leave those to the scope as well.
            if (ambiguous.Contains(name) || (method.AsyncMethod != null && candidates.ContainsKey(name + "Async")))
            {
                continue;
            }

            var hasSyncGlobal = method.Method != null;
            var hasAsyncGlobal = method.AsyncMethod != null;

            if (hasSyncGlobal)
            {
                var factory = method.Method;
                options.AddLazyGlobal(name, engine => CreateGlobal(engine, name, factory), GlobalPropertyFlags);
            }

            if (hasAsyncGlobal)
            {
                var asyncName = name + "Async";
                var factory = method.AsyncMethod;
                options.AddLazyGlobal(asyncName, engine => CreateGlobal(engine, asyncName, factory), GlobalPropertyFlags);
            }

            if (hasSyncGlobal || hasAsyncGlobal)
            {
                lazyGlobals[name] = new LazyGlobalMethod(method, hasSyncGlobal, hasAsyncGlobal);
            }
        }

        return lazyGlobals;
    }

    private static JsValue CreateGlobal(Engine engine, string name, Func<IServiceProvider, Delegate> factory)
    {
        // A global declared on the shared options cannot capture a service provider, because the options
        // outlive any one evaluation. The scope records the ones it belongs to in the engine's
        // [[HostDefined]] slot, which Jint reserves for the host and which no part of the engine reads. A
        // scope created without services records that instead, and its globals are built without services,
        // as the methods handed to that scope are.
        var hostDefined = engine.Advanced.HostDefined;
        var serviceProvider = hostDefined as IServiceProvider;

        if (serviceProvider is null && !ReferenceEquals(hostDefined, JavaScriptScope.NoServices))
        {
            // The lazy property stores whatever this returns and never runs again, so returning a value here
            // would leave the global permanently undefined and fail as 'x is not a function' somewhere else.
            // Reaching this means an engine was built from these options without a scope, or that the slot
            // already held something of the caller's own when the scope was built - either way a defect in
            // the caller rather than a state a script should have to cope with.
            throw new InvalidOperationException(
                $"No scripting scope is associated with the engine reading the global '{name}'. Engines that expose the globals of the registered {nameof(IGlobalMethodProvider)} instances must be created through {nameof(IScriptingEngine)}.{nameof(CreateScope)}, and must not have their {nameof(Engine)}.{nameof(Engine.Advanced)}.{nameof(Engine.AdvancedOperations.HostDefined)} slot used for anything else.");
        }

        return CreateGlobal(engine, serviceProvider, factory);
    }

    /// <summary>
    /// Builds the value a global resolves to, from the services of the scope the global belongs to.
    /// </summary>
    /// <remarks>
    /// This is only equivalent to what <c>Engine.SetValue(string, Delegate)</c> installs while no
    /// <c>IObjectConverter</c> is registered on the options: <c>FromObject</c> consults the registered
    /// converters before it falls back to wrapping the delegate, so a converter handling <see cref="Delegate"/>
    /// would replace every global created here with whatever it returns. Jint 4.x offers no public way to
    /// wrap a delegate that bypasses the converters other than <c>SetValue</c> itself, which is eager.
    /// </remarks>
    internal static JsValue CreateGlobal(Engine engine, IServiceProvider serviceProvider, Func<IServiceProvider, Delegate> factory)
        => JsValue.FromObject(engine, factory(serviceProvider));

    /// <summary>
    /// A <see cref="GlobalMethod"/> whose globals are declared on the engine options, and which of the two
    /// globals it can contribute are covered by that declaration.
    /// </summary>
    internal readonly record struct LazyGlobalMethod(GlobalMethod Method, bool HasSyncGlobal, bool HasAsyncGlobal);
}
