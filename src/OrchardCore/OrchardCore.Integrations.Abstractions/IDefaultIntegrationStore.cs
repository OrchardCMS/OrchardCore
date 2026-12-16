namespace OrchardCore.Integrations;

/// <summary>
/// Keeps the default integration of a type of integrations, used when no integration of that type is selected, such
/// as the default email provider. It is registered by the feature exposing the type.
/// </summary>
public interface IDefaultIntegrationStore
{
    /// <summary>
    /// Gets the technical name of the type of integrations, e.g. <c>Email</c>.
    /// </summary>
    string IntegrationType { get; }

    /// <summary>
    /// Gets the identifier of the integration used by default, or <see langword="null"/> when there is none.
    /// </summary>
    Task<string> GetDefaultIdAsync();

    /// <summary>
    /// Makes an integration the default one of its type.
    /// </summary>
    /// <param name="integrationId">The identifier of the integration.</param>
    Task SetDefaultIdAsync(string integrationId);
}
