namespace OrchardCore.OpenId.Settings;

/// <summary>
/// Defines when the OpenID client sends a pushed authorization request (PAR) to the identity provider.
/// </summary>
public enum OpenIdPushedAuthorizationBehavior
{
    /// <summary>
    /// Sends a pushed authorization request when the identity provider advertises a PAR endpoint.
    /// </summary>
    UseIfAvailable = 0,

    /// <summary>
    /// Never sends a pushed authorization request.
    /// </summary>
    Disable = 1,

    /// <summary>
    /// Always sends a pushed authorization request, and fails the sign-in when the identity provider doesn't advertise a PAR endpoint.
    /// </summary>
    Require = 2,
}
