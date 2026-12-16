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

    /// <summary>
    /// Gets or sets whether the integration is the default one of its type.
    /// </summary>
    public bool IsDefault { get; set; }

    public IntegrationProvider Provider { get; set; }

    /// <summary>
    /// Gets or sets whether the provider of the integration is managed from the page listing its integrations.
    /// </summary>
    public bool HasInstances { get; set; }

    /// <summary>
    /// Gets or sets the credentials entered on the create page before a validation error, protected, so that they are
    /// kept when the form is submitted again.
    /// </summary>
    public string PendingCredentials { get; set; }

    public dynamic Editor { get; set; }
}
