using OrchardCore.Admin;
using OrchardCore.Infrastructure.Entities;
using OrchardCore.Integrations.Models;

namespace OrchardCore.Integrations.ViewModels;

/// <summary>
/// The model of the page listing the providers that have integrations.
/// </summary>
public sealed class IntegrationsIndexViewModel : ListEntitiesViewModel<IntegrationProviderEntry, IntegrationListOptions>
{
    /// <summary>
    /// Gets or sets the providers that can be configured, grouped by type of integrations.
    /// </summary>
    public IReadOnlyList<IntegrationProviderGroupViewModel> ProviderGroups { get; set; } = [];

    /// <summary>
    /// Gets or sets the number of integrations of each provider, by technical name.
    /// </summary>
    public IReadOnlyDictionary<string, int> IntegrationCounts { get; set; } = new Dictionary<string, int>();

    /// <summary>
    /// Gets or sets the data context for rendering the providers with the configured layout.
    /// </summary>
    public AdminListContext List { get; set; }
}

/// <summary>
/// The providers of a type of integrations.
/// </summary>
public sealed class IntegrationProviderGroupViewModel
{
    public IntegrationTypeEntry Type { get; set; }

    public IReadOnlyList<IntegrationProvider> Providers { get; set; } = [];
}
