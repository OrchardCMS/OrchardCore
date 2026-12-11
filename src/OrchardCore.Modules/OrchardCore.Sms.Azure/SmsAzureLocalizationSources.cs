using OrchardCore.Localization;

namespace OrchardCore.Sms.Azure;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Sms.Azure.SmsAzureLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class SmsAzureLocalizationSources
{
    /// <summary>The "Azure Communication Services" tab name.</summary>
    public static readonly LocalizationSource AzureCommunicationServices = LocalizationSource.Create("Azure Communication Services", typeof(SmsAzureLocalizationSources),
        note: "Tab name.");

    /// <summary>The "Azure provider" card name.</summary>
    public static readonly LocalizationSource AzureProvider = LocalizationSource.Create("Azure provider", typeof(SmsAzureLocalizationSources),
        note: "Card name.");
}
