using OrchardCore.Admin;
using OrchardCore.Infrastructure.Entities;
using OrchardCore.Integrations.Models;

namespace OrchardCore.Integrations.ViewModels;

/// <summary>
/// The model of the page listing the integrations.
/// </summary>
public sealed class IntegrationsIndexViewModel : ListEntitiesViewModel<Integration, IntegrationListOptions>
{
    /// <summary>
    /// Gets or sets the providers that can be added, grouped by type of integrations.
    /// </summary>
    public IReadOnlyList<IntegrationProviderGroupViewModel> ProviderGroups { get; set; } = [];

    /// <summary>
    /// Gets or sets the data context for rendering the integrations with the configured layout.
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
