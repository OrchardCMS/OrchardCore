using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.DisplayManagement;

namespace OrchardCore.OpenId.ViewModels;

/// <summary>
/// Describes the authentication of the Pomi CLI.
/// </summary>
public class RemoteManagementCliViewModel
{
    /// <summary>
    /// Gets or sets whether the application of the CLI and the device authorization flow are configured.
    /// </summary>
    [BindNever]
    public bool IsConfigured { get; set; }

    /// <summary>
    /// Gets or sets the content of the page, built by the display drivers of <see cref="RemoteManagementCliViewModel"/>.
    /// </summary>
    [BindNever]
    public IShape Editor { get; set; }
}
