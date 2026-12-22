using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using OrchardCore.Infrastructure.Entities;

namespace OrchardCore.Integrations.ViewModels;

/// <summary>
/// The search, the type filter and the bulk action of the page listing the integrations.
/// </summary>
public sealed class IntegrationListOptions : ModelOptions<IntegrationBulkAction>
{
    /// <summary>
    /// Gets or sets the name of the type of integrations to list, such as <c>Email</c>, or <see langword="null"/> to
    /// list the integrations of every type.
    /// </summary>
    public string Type { get; set; }

    /// <summary>
    /// Gets or sets the types the list can be filtered by.
    /// </summary>
    [BindNever]
    public List<SelectListItem> Types { get; set; }
}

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
