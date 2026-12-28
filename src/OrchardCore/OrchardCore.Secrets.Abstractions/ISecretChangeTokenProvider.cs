using Microsoft.Extensions.Primitives;

namespace OrchardCore.Secrets;

/// <summary>
/// Notifies the changes of the secrets of the tenant, so the options configured from secrets can be rebuilt
/// without reloading the tenant.
/// </summary>
/// <remarks>
/// The <see cref="ISecretManager"/> notifies a change whenever a secret is saved or removed, and the secret store
/// operations whenever secrets are moved. A secret store whose secrets can change outside of the
/// <see cref="ISecretManager"/>, such as a store that rotates them, calls <see cref="NotifyChangedAsync"/>. The change
/// is signaled to all the instances of the tenant.
/// </remarks>
public interface ISecretChangeTokenProvider
{
    /// <summary>
    /// Gets a change token that is triggered the next time a secret changes.
    /// </summary>
    IChangeToken GetChangeToken();

    /// <summary>
    /// Notifies that one or more secrets have changed.
    /// </summary>
    Task NotifyChangedAsync();
}
