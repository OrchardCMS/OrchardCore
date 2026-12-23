using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.DisplayManagement;

namespace OrchardCore.OpenId.ViewModels;

/// <summary>
/// Describes the shared remote management authentication of the tenant.
/// </summary>
public class RemoteManagementViewModel
{
    /// <summary>
    /// Gets or sets the state of the settings remote management requires.
    /// </summary>
    [BindNever]
    public RemoteManagementConfigurationStatus Status { get; set; }

    /// <summary>
    /// Gets or sets whether the Pomi CLI can be configured, i.e. its feature is enabled.
    /// </summary>
    [BindNever]
    public bool IsCliEnabled { get; set; }

    /// <summary>
    /// Gets or sets whether MCP clients can be configured, i.e. their feature is enabled.
    /// </summary>
    [BindNever]
    public bool IsMcpEnabled { get; set; }

    /// <summary>
    /// Gets or sets the content of the page, built by the display drivers of <see cref="RemoteManagementViewModel"/>.
    /// </summary>
    [BindNever]
    public IShape Editor { get; set; }
}
