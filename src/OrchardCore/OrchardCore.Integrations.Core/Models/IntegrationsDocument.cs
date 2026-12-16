using OrchardCore.Data.Documents;

namespace OrchardCore.Integrations.Models;

/// <summary>
/// The document storing the integrations of a tenant.
/// </summary>
public sealed class IntegrationsDocument : Document
{
    /// <summary>
    /// Gets or sets the integrations, by identifier.
    /// </summary>
    public Dictionary<string, Integration> Integrations { get; set; } = [];
}
