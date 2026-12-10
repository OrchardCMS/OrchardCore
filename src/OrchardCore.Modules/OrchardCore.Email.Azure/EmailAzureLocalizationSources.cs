using OrchardCore.Localization;

namespace OrchardCore.Email.Azure;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Email.Azure.EmailAzureLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class EmailAzureLocalizationSources
{
    /// <summary>The "Azure Communication Services" tab name.</summary>
    public static readonly LocalizationSource AzureCommunicationServices = LocalizationSource.Create("Azure Communication Services", typeof(EmailAzureLocalizationSources),
        note: "Tab name.");

    /// <summary>The "Azure provider" card name.</summary>
    public static readonly LocalizationSource AzureProvider = LocalizationSource.Create("Azure provider", typeof(EmailAzureLocalizationSources),
        note: "Card name.");
}
