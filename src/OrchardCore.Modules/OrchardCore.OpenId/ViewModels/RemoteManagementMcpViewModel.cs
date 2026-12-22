using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.DisplayManagement;

namespace OrchardCore.OpenId.ViewModels;

/// <summary>
/// Describes a public OAuth client that connects to the tenant's MCP endpoint.
/// </summary>
public class RemoteManagementMcpViewModel
{
    /// <summary>
    /// Gets or sets the application's unique client identifier.
    /// </summary>
    [Required, StringLength(100)]
    public string ClientId { get; set; } = "orchardcore-mcp";

    /// <summary>
    /// Gets or sets one exact OAuth callback URI per line.
    /// </summary>
    [Required]
    public string RedirectUris { get; set; }

    /// <summary>
    /// Gets or sets whether this application's MCP security requirements are configured.
    /// </summary>
    [BindNever]
    public bool IsConfigured { get; set; }

    /// <summary>
    /// Gets or sets the editor of the client, built by the display drivers of <see cref="RemoteManagementMcpViewModel"/>.
    /// </summary>
    [BindNever, JsonIgnore]
    public IShape Editor { get; set; }
}
