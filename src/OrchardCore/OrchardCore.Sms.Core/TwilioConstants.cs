namespace OrchardCore.Sms;

public static class TwilioConstants
{
    /// <summary>
    /// The technical name of the Twilio integration provider, which is the identifier of its feature.
    /// </summary>
    public const string ProviderName = "OrchardCore.Sms.Twilio";

    /// <summary>
    /// The prefix of the name suggested for the secret holding the auth token of a Twilio integration.
    /// </summary>
    public const string SecretNamePrefix = "Twilio";

    public static class SecretNames
    {
        public const string AuthToken = "Twilio.AuthToken";
    }
}
