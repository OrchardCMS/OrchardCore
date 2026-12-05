namespace OrchardCore.Sms;

public static class TwilioConstants
{
    /// <summary>
    /// The technical name of the Twilio integration provider, which is the identifier of its feature.
    /// </summary>
    public const string ProviderName = "OrchardCore.Sms.Twilio";

    /// <summary>
    /// The identifier of the feature holding the editor of Twilio integrations, enabled with the Integrations and the
    /// SMS features, so that a Twilio integration can be configured before the Twilio provider is enabled.
    /// </summary>
    public const string UIFeatureId = "OrchardCore.Sms.Twilio.UI";

    /// <summary>
    /// The prefix of the name suggested for the secret holding the auth token of a Twilio integration.
    /// </summary>
    public const string SecretNamePrefix = "Twilio";

    public static class SecretNames
    {
        public const string AuthToken = "Twilio.AuthToken";
    }
}
