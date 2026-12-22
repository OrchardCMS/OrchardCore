namespace OrchardCore.Email.Azure;

public static class AzureEmailConstants
{
    /// <summary>
    /// The technical name of the Azure Communication Services email integration provider, which is the identifier
    /// of its feature.
    /// </summary>
    public const string ProviderName = "OrchardCore.Email.Azure";

    /// <summary>
    /// The identifier of the feature holding the editor of the integrations, enabled with the Integrations and the
    /// Email features, so that an integration can be configured before the provider is enabled.
    /// </summary>
    public const string UIFeatureId = "OrchardCore.Email.Azure.UI";

    /// <summary>
    /// The purpose of the Data Protection protector of the connection string kept in the settings of the integrations.
    /// </summary>
    /// <remarks>
    /// The value is the one used by the settings before integrations, so that migrated connection strings can still be read.
    /// </remarks>
    public const string ProtectorName = "AzureEmailProtector";

    /// <summary>
    /// The prefix of the name suggested for the secret holding the connection string of an integration.
    /// </summary>
    public const string SecretNamePrefix = "AzureEmail";

    public static class SecretNames
    {
        public const string ConnectionString = "AzureEmail.ConnectionString";
    }
}
