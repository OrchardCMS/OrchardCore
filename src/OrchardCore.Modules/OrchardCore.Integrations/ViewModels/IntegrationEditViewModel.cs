using OrchardCore.Integrations.Models;

namespace OrchardCore.Integrations.ViewModels;

/// <summary>
/// The model of the pages creating and editing an integration.
/// </summary>
public sealed class IntegrationEditViewModel
{
    public string Id { get; set; }

    public string DisplayName { get; set; }

    /// <summary>
    /// Gets or sets whether the integration is defined in the configuration of the tenant, and can't be changed.
    /// </summary>
    public bool IsReadOnly { get; set; }

    public IntegrationProvider Provider { get; set; }

    public dynamic Editor { get; set; }
}
