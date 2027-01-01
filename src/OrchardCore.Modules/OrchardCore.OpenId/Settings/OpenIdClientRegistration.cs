using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace OrchardCore.OpenId.Settings;

/// <summary>
/// Represents an OpenID Connect client, used to sign in with an identity provider. The default client is kept in the
/// <see cref="OpenIdClientSettings"/> of the site, under the name <see cref="OpenIdConstants.Client.DefaultProviderName"/>,
/// and the other clients are stored apart.
/// </summary>
public sealed class OpenIdClientRegistration : OpenIdClientSettings
{
    /// <summary>
    /// Gets or sets the unique name of the client. It's used as the name of the authentication scheme and
    /// as the login provider of the user accounts linked to the identity provider, so it shouldn't be changed
    /// once users signed in with it.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Gets whether this is the default client, kept in the <see cref="OpenIdClientSettings"/> of the site.
    /// </summary>
    [JsonIgnore]
    public bool IsDefault
        => string.Equals(Name, OpenIdConstants.Client.DefaultProviderName, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Creates the default client from the <see cref="OpenIdClientSettings"/> of the site.
    /// </summary>
    /// <param name="settings">The client settings of the site.</param>
    /// <returns>A copy of the settings, named <see cref="OpenIdConstants.Client.DefaultProviderName"/>.</returns>
    public static OpenIdClientRegistration FromSettings(OpenIdClientSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var registration = JObject.FromObject(settings).ToObject<OpenIdClientRegistration>();
        registration.Name = OpenIdConstants.Client.DefaultProviderName;

        return registration;
    }

    /// <summary>
    /// Creates the <see cref="OpenIdClientSettings"/> of the site from the default client.
    /// </summary>
    /// <returns>A copy of the client, without its name.</returns>
    public OpenIdClientSettings ToSettings()
    {
        var settings = JObject.FromObject(this);
        settings.Remove(nameof(Name));

        return settings.ToObject<OpenIdClientSettings>();
    }
}
