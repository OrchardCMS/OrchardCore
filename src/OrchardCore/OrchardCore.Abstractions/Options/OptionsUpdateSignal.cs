using System.Runtime.ExceptionServices;
using OrchardCore.Environment.Cache;

namespace OrchardCore.Environment.Options;

/// <summary>
/// Builds the distributed signal key used to invalidate a specific options type and name.
/// </summary>
public static class OptionsUpdateSignal
{
    private const string Prefix = "OrchardCore.Environment.Options.Update:";

    /// <summary>
    /// The distributed signal key that invalidates every options instance observed through a
    /// <see cref="SignalOptionsChangeTokenSource{TOptions}"/>, whatever its type and name.
    /// </summary>
    public const string AllKey = Prefix + "*";

    /// <summary>
    /// The number of times <see cref="AllKey"/> is signaled by <see cref="SignalAllAsync(ISignal)"/>.
    /// </summary>
    /// <remarks>
    /// An <see cref="Microsoft.Extensions.Options.IOptionsMonitor{TOptions}"/> rebuilds an options instance as soon
    /// as it is invalidated. When all the options are invalidated at once, an options instance built from other
    /// options may be rebuilt before them, so from their previous values. Each additional invalidation rebuilds one
    /// more level of options built from up to date options, e.g. settings, then the options of an authentication
    /// handler built from them, then the authentication options built from the handler options.
    /// </remarks>
    internal const int AllKeySignalCount = 4;

    /// <summary>
    /// Invalidates every signal-backed options instance, whatever its type and name, including the options
    /// built from other signal-backed options.
    /// </summary>
    /// <param name="signal">The Orchard Core signal service.</param>
    public static Task SignalAllAsync(ISignal signal)
    {
        ArgumentNullException.ThrowIfNull(signal);

        return SignalAllAsync(signal.SignalTokenAsync);
    }

    /// <summary>
    /// Invalidates every signal-backed options instance with the provided delegate, e.g. to only signal them locally.
    /// </summary>
    /// <param name="signalTokenAsync">The delegate signaling a key.</param>
    internal static async Task SignalAllAsync(Func<string, Task> signalTokenAsync)
    {
        Exception exception = null;

        for (var i = 0; i < AllKeySignalCount; i++)
        {
            try
            {
                await signalTokenAsync(AllKey);
            }
            catch (AggregateException ex)
            {
                // Options that can't be rebuilt should not prevent the other ones from being up to date.
                exception = ex;
            }
        }

        if (exception is not null)
        {
            ExceptionDispatchInfo.Throw(exception);
        }
    }

    /// <summary>
    /// Gets the distributed signal key for the specified options type and name.
    /// </summary>
    /// <param name="optionsType">The options type to invalidate.</param>
    /// <param name="name">The named options instance to invalidate.</param>
    public static string GetKey(Type optionsType, string name)
    {
        ArgumentNullException.ThrowIfNull(optionsType);

        name ??= Microsoft.Extensions.Options.Options.DefaultName;

        var typeName = optionsType.AssemblyQualifiedName ?? optionsType.FullName ?? optionsType.Name;

        return $"{Prefix}{typeName.Length}:{typeName}:{name.Length}:{name}";
    }
}
