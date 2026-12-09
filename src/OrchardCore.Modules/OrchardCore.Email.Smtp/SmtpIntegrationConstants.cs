namespace OrchardCore.Email.Smtp;

/// <summary>
/// The constants of the SMTP integration provider.
/// </summary>
public static class SmtpIntegrationConstants
{
    /// <summary>
    /// The technical name of the SMTP integration provider, which is the identifier of its feature.
    /// </summary>
    public const string ProviderName = "OrchardCore.Email.Smtp";

    /// <summary>
    /// The identifier of the feature holding the editor of SMTP integrations, enabled with the Integrations and the
    /// Email features, so that an SMTP integration can be configured before the SMTP provider is enabled.
    /// </summary>
    public const string UIFeatureId = "OrchardCore.Email.Smtp.UI";

    /// <summary>
    /// The purpose of the Data Protection protector of the password kept in the settings of SMTP integrations.
    /// </summary>
    /// <remarks>
    /// The value is the one used by the SMTP settings before integrations, so that migrated passwords can still be read.
    /// </remarks>
    public const string ProtectorName = "SmtpSettingsConfiguration";

    /// <summary>
    /// The prefix of the name suggested for the secret holding the password of an SMTP integration.
    /// </summary>
    public const string SecretNamePrefix = "Smtp";
}
