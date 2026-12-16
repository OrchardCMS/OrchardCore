using OrchardCore.Admin;
using OrchardCore.Infrastructure.Entities;
using OrchardCore.Integrations.Models;

namespace OrchardCore.Integrations.ViewModels;

/// <summary>
/// The model of the page listing the integrations of a provider that can have several ones.
/// </summary>
public sealed class IntegrationInstancesViewModel : ListEntitiesViewModel<Integration, IntegrationListOptions>
{
    public IntegrationProvider Provider { get; set; }

    /// <summary>
    /// Gets or sets the data context for rendering the integrations with the configured layout.
    /// </summary>
    public AdminListContext List { get; set; }
}
