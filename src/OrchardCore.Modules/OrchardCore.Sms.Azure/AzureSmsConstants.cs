namespace OrchardCore.Sms.Azure;

public static class AzureSmsConstants
{
    /// <summary>
    /// The technical name of the Azure Communication Services SMS integration provider, which is the identifier of
    /// its feature.
    /// </summary>
    public const string ProviderName = "OrchardCore.Sms.Azure";

    /// <summary>
    /// The purpose of the Data Protection protector of the connection string kept in the settings of the integrations.
    /// </summary>
    /// <remarks>
    /// The value is the one used by the settings before integrations, so that migrated connection strings can still be read.
    /// </remarks>
    public const string ProtectorName = "AzureSmsProtector";

    /// <summary>
    /// The prefix of the name suggested for the secret holding the connection string of an integration.
    /// </summary>
    public const string SecretNamePrefix = "AzureSms";

    public static class SecretNames
    {
        public const string ConnectionString = "AzureSms.ConnectionString";
    }
}
