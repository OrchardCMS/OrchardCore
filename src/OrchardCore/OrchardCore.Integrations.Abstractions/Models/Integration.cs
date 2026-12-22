using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using OrchardCore.Entities;

namespace OrchardCore.Integrations.Models;

/// <summary>
/// Represents an integration: a named and configured instance of an integration provider, such as an SMTP server
/// used to send email or a Twilio account used to send SMS messages.
/// </summary>
/// <remarks>
/// The settings of the provider are stored in the <see cref="Entity.Properties"/> of the integration, usually as one
/// object per settings type, e.g. <c>integration.As&lt;SmtpSettings&gt;()</c>.
/// </remarks>
public sealed class Integration : Entity
{
    /// <summary>
    /// Gets or sets the unique identifier of the integration.
    /// </summary>
    public string Id { get; set; }

    /// <summary>
    /// Gets or sets the name of the integration, unique within a tenant, shown to users wherever the integration can
    /// be selected.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the technical name of the provider of the integration, which is the identifier of the feature
    /// declaring it with an <see cref="OrchardCore.Modules.Manifest.IntegrationProviderAttribute"/>.
    /// </summary>
    public string ProviderName { get; set; }

    /// <summary>
    /// Gets or sets whether the integration is enabled. A disabled integration keeps its settings but is not used.
    /// </summary>
    public bool IsEnabled { get; set; }

    /// <summary>
    /// Gets or sets when the integration was created, in UTC.
    /// </summary>
    public DateTime CreatedUtc { get; set; }

    /// <summary>
    /// Gets or sets when the integration was last updated, in UTC.
    /// </summary>
    public DateTime? ModifiedUtc { get; set; }

    /// <summary>
    /// Gets or sets the name of the user who created the integration.
    /// </summary>
    public string Author { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the user who created the integration.
    /// </summary>
    public string OwnerId { get; set; }

    /// <summary>
    /// Gets or sets whether the integration is defined in the configuration of the tenant, in the
    /// <c>OrchardCore:Integrations</c> section, in which case it can't be changed or deleted from the admin.
    /// </summary>
    [JsonIgnore]
    public bool IsReadOnly { get; set; }

    /// <summary>
    /// Creates a deep copy of the integration, which can be changed without changing the cached instance.
    /// </summary>
    public Integration Clone()
        => new()
        {
            Id = Id,
            Name = Name,
            ProviderName = ProviderName,
            IsEnabled = IsEnabled,
            CreatedUtc = CreatedUtc,
            ModifiedUtc = ModifiedUtc,
            Author = Author,
            OwnerId = OwnerId,
            IsReadOnly = IsReadOnly,
            Properties = Properties?.DeepClone() as JsonObject ?? [],
        };
}
