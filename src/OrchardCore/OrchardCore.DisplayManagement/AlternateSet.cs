using System.Collections;
using System.Runtime.CompilerServices;

namespace OrchardCore.DisplayManagement;

/// <summary>
/// An immutable, ordered set of shape type names, used for the alternates and the wrappers of a <see cref="Shape"/>.
/// The last alternate has the highest priority.
/// </summary>
/// <remarks>
/// Instances can be shared by many shapes and be kept in static fields. Sets holding the same names in the same order
/// are equal, which is how the renderer finds the template it already resolved for a set of alternates.
/// </remarks>
[CollectionBuilder(typeof(AlternateSet), nameof(Create))]
public sealed class AlternateSet : IReadOnlyList<string>, IEquatable<AlternateSet>
{
    /// <summary>
    /// The set without any name.
    /// </summary>
    public static readonly AlternateSet Empty = new([]);

    private readonly string[] _names;
    private readonly int _hashCode;

    private AlternateSet(string[] names)
    {
        _names = names;

        var hashCode = new HashCode();

        foreach (var name in names)
        {
            hashCode.Add(name, StringComparer.Ordinal);
        }

        _hashCode = hashCode.ToHashCode();
    }

    /// <summary>
    /// Creates a set from names ordered from the lowest to the highest priority. Duplicates are ignored.
    /// </summary>
    public static AlternateSet Create(params ReadOnlySpan<string> names)
    {
        if (names.IsEmpty)
        {
            return Empty;
        }

        var unique = new List<string>(names.Length);

        foreach (var name in names)
        {
            ArgumentNullException.ThrowIfNull(name);

            if (!unique.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                unique.Add(name);
            }
        }

        return new AlternateSet([.. unique]);
    }

    /// <inheritdoc />
    public int Count => _names.Length;

    /// <inheritdoc />
    public string this[int index] => _names[index];

    /// <summary>
    /// Whether the set holds a name. The comparison ignores the case, like the names of the templates.
    /// </summary>
    public bool Contains(string name)
    {
        foreach (var existing in _names)
        {
            if (string.Equals(existing, name, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Returns a set with a name added last, or this set when it already holds the name.
    /// </summary>
    public AlternateSet Add(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        return Contains(name) ? this : new AlternateSet([.. _names, name]);
    }

    /// <summary>
    /// Returns a set with the names of another set added last, except the ones this set already holds.
    /// </summary>
    public AlternateSet AddRange(AlternateSet names)
    {
        ArgumentNullException.ThrowIfNull(names);

        if (names.Count == 0)
        {
            return this;
        }

        return Count == 0 ? names : Create([.. _names, .. names._names]);
    }

    /// <summary>
    /// Returns a set without a name, or this set when it doesn't hold the name.
    /// </summary>
    public AlternateSet Remove(string name)
    {
        if (!Contains(name))
        {
            return this;
        }

        return Count == 1 ? Empty : new AlternateSet(Array.FindAll(_names, x => !string.Equals(x, name, StringComparison.OrdinalIgnoreCase)));
    }

    /// <inheritdoc />
    public bool Equals(AlternateSet other)
        => ReferenceEquals(this, other) ||
            (other is not null && _hashCode == other._hashCode && _names.AsSpan().SequenceEqual(other._names));

    /// <inheritdoc />
    public override bool Equals(object obj) => Equals(obj as AlternateSet);

    /// <inheritdoc />
    public override int GetHashCode() => _hashCode;

    /// <inheritdoc />
    public override string ToString() => string.Join(", ", _names);

    /// <inheritdoc />
    public IEnumerator<string> GetEnumerator() => ((IEnumerable<string>)_names).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => _names.GetEnumerator();
}
