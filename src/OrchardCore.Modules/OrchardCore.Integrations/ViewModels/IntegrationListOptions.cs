using OrchardCore.Infrastructure.Entities;

namespace OrchardCore.Integrations.ViewModels;

/// <summary>
/// The search and the bulk action of the page listing the integrations.
/// </summary>
public sealed class IntegrationListOptions : ModelOptions<IntegrationBulkAction>;

/// <summary>
/// The actions that can be applied to several integrations at once.
/// </summary>
public enum IntegrationBulkAction
{
    /// <summary>
    /// No action.
    /// </summary>
    None,

    /// <summary>
    /// Enables the selected integrations.
    /// </summary>
    Enable,

    /// <summary>
    /// Disables the selected integrations.
    /// </summary>
    Disable,

    /// <summary>
    /// Deletes the selected integrations.
    /// </summary>
    Remove,
}
