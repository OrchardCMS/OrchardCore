using Microsoft.Extensions.Localization;

namespace OrchardCore.Integrations.Models;

/// <summary>
/// Describes a type of integrations, such as <c>Email</c> or <c>Sms</c>, exposed by the feature consuming them.
/// </summary>
public sealed class IntegrationTypeEntry
{
    /// <summary>
    /// Initializes a new instance of the <see cref="IntegrationTypeEntry"/> class.
    /// </summary>
    /// <param name="name">The technical name of the type.</param>
    public IntegrationTypeEntry(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);

        Name = name;
    }

    /// <summary>
    /// Gets the technical name of the type, matching <see cref="OrchardCore.Modules.Manifest.IntegrationProviderAttribute.IntegrationTypes"/>.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets or sets the name of the type shown to users.
    /// </summary>
    public LocalizedString DisplayName { get; set; }

    /// <summary>
    /// Gets or sets the description of the type shown to users.
    /// </summary>
    public LocalizedString Description { get; set; }

    /// <summary>
    /// Gets or sets the CSS classes of the icon of the type, used for providers that don't declare their own.
    /// </summary>
    public string Icon { get; set; }

    /// <summary>
    /// Gets or sets the position of the type among the other types; types are sorted by position, then by name.
    /// </summary>
    public int Position { get; set; }
}
