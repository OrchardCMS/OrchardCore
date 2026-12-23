using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.DisplayManagement;

namespace OrchardCore.OpenId.ViewModels;

/// <summary>
/// Describes how MCP clients connect to the tenant.
/// </summary>
public class RemoteManagementMcpAuthenticationViewModel
{
    /// <summary>
    /// Gets or sets whether the shared authentication MCP clients use is configured.
    /// </summary>
    [BindNever]
    public bool IsReady { get; set; }

    /// <summary>
    /// Gets or sets whether compatible clients can register automatically.
    /// </summary>
    [BindNever]
    public bool AllowDynamicClientRegistration { get; set; }

    /// <summary>
    /// Gets or sets the content of the page, built by the display drivers of <see cref="RemoteManagementMcpAuthenticationViewModel"/>.
    /// </summary>
    [BindNever]
    public IShape Editor { get; set; }
}
