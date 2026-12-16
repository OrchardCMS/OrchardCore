using System.Collections.Frozen;
using OrchardCore.Integrations.Models;

namespace OrchardCore.Integrations;

/// <summary>
/// Holds the types of integrations exposed by the enabled features.
/// </summary>
/// <remarks>
/// A type is added by the feature that consumes its integrations, with
/// <c>services.AddIntegrationType()</c>.
/// The Integrations page only lists the providers of the types registered here.
/// </remarks>
public sealed class IntegrationOptions
{
    private readonly Dictionary<string, IntegrationTypeEntry> _types = new(StringComparer.OrdinalIgnoreCase);

    private FrozenDictionary<string, IntegrationTypeEntry> _readonlyTypes;

    /// <summary>
    /// Gets the registered types of integrations, by technical name.
    /// </summary>
    public IReadOnlyDictionary<string, IntegrationTypeEntry> Types
        => _readonlyTypes ??= _types.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Adds a type of integrations, or configures the type with the same name when it was already added.
    /// </summary>
    /// <param name="name">The technical name of the type.</param>
    /// <param name="configure">An action configuring the type.</param>
    public IntegrationOptions AddType(string name, Action<IntegrationTypeEntry> configure = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);

        if (!_types.TryGetValue(name, out var entry))
        {
            entry = new IntegrationTypeEntry(name);
            _types.Add(name, entry);
            _readonlyTypes = null;
        }

        configure?.Invoke(entry);

        return this;
    }
}
