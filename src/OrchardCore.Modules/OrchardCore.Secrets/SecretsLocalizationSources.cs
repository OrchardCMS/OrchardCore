using OrchardCore.Localization;

namespace OrchardCore.Secrets;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Secrets.SecretsLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class SecretsLocalizationSources
{
    /// <summary>The "Encryption" card name.</summary>
    public static readonly LocalizationSource Encryption = LocalizationSource.Create("Encryption", typeof(SecretsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Destination" card name.</summary>
    public static readonly LocalizationSource Destination = LocalizationSource.Create("Destination", typeof(SecretsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Key" card name, of the value of an RSA key secret.</summary>
    public static readonly LocalizationSource Key = LocalizationSource.Create("Key", typeof(SecretsLocalizationSources),
        note: "Card name, of the value of an RSA key secret.");

    /// <summary>The "Certificate" card name, of the value of an X.509 certificate secret.</summary>
    public static readonly LocalizationSource Certificate = LocalizationSource.Create("Certificate", typeof(SecretsLocalizationSources),
        note: "Card name, of the value of an X.509 certificate secret.");

    /// <summary>The "Value" card name, of the value of a secret.</summary>
    public static readonly LocalizationSource Value = LocalizationSource.Create("Value", typeof(SecretsLocalizationSources),
        note: "Card name, of the value of a secret.");
}
