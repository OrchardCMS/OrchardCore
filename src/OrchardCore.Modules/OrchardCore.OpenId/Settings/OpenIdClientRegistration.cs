using System.Text.Json.Nodes;

namespace OrchardCore.OpenId.Settings;

/// <summary>
/// Represents an OpenID Connect client, used to sign in with an identity provider.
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
    /// Gets the path of the redirection endpoint of a client that doesn't set one: <c>signin-oidc</c> for the client
    /// named <see cref="OpenIdConstants.Client.DefaultProviderName"/>, the client created from the former client settings
    /// of the site, and <c>signin-oidc-{name}</c>, with the name in lowercase, for the other clients.
    /// </summary>
    /// <param name="name">The name of the client.</param>
    public static string GetDefaultCallbackPath(string name)
        => GetDefaultPath(OpenIdConstants.Client.DefaultCallbackPath, name);

    /// <summary>
    /// Gets the path of the post-logout redirection endpoint of a client that doesn't set one: <c>signout-callback-oidc</c>
    /// for the client named <see cref="OpenIdConstants.Client.DefaultProviderName"/>, and <c>signout-callback-oidc-{name}</c>,
    /// with the name in lowercase, for the other clients.
    /// </summary>
    /// <param name="name">The name of the client.</param>
    public static string GetDefaultSignedOutCallbackPath(string name)
        => GetDefaultPath(OpenIdConstants.Client.DefaultSignedOutCallbackPath, name);

    /// <summary>
    /// Creates a client from the <see cref="OpenIdClientSettings"/> the client feature kept in the site settings before it
    /// managed several clients. The client is named <see cref="OpenIdConstants.Client.DefaultProviderName"/>, the authentication
    /// scheme of those settings, so the user accounts linked to the identity provider and its callback paths keep working.
    /// </summary>
    /// <param name="settings">The client settings of the site.</param>
    public static OpenIdClientRegistration FromSettings(OpenIdClientSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var registration = JObject.FromObject(settings).ToObject<OpenIdClientRegistration>();
        registration.Name = OpenIdConstants.Client.DefaultProviderName;

        // The settings didn't require a display name; the login page then showed the name of the scheme.
        if (string.IsNullOrWhiteSpace(registration.DisplayName))
        {
            registration.DisplayName = OpenIdConstants.Client.DefaultProviderName;
        }

        return registration;
    }

    private static string GetDefaultPath(string path, string name)
        => string.Equals(name, OpenIdConstants.Client.DefaultProviderName, StringComparison.OrdinalIgnoreCase)
            ? path
            : $"{path}-{name?.ToLowerInvariant()}";
}
