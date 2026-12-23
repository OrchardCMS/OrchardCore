using System.Collections.Concurrent;

namespace OrchardCore.DisplayManagement;

/// <summary>
/// Keeps the alternates computed from a key, to not build them for each rendered shape.
/// </summary>
/// <typeparam name="TKey">
/// The values the alternates are made of, usually a string or a tuple. Use values with a bounded number of
/// combinations, such as content types, display types or zone names, as nothing is evicted.
/// </typeparam>
/// <example>
/// <code>
/// private static readonly AlternateCache&lt;string&gt; s_alternates = new(static zone => ["Zone__" + zone]);
///
/// shape.AddAlternates(s_alternates.Get(zoneName));
/// </code>
/// </example>
public sealed class AlternateCache<TKey>
    where TKey : notnull
{
    private readonly ConcurrentDictionary<TKey, AlternateSet> _sets = new();
    private readonly Func<TKey, AlternateSet> _factory;

    /// <param name="factory">Builds the alternates of a key, from the lowest to the highest priority.</param>
    public AlternateCache(Func<TKey, AlternateSet> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);

        _factory = factory;
    }

    /// <summary>
    /// Returns the alternates of a key.
    /// </summary>
    public AlternateSet Get(TKey key) => _sets.GetOrAdd(key, _factory);
}
