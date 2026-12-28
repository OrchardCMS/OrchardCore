using OrchardCore.Localization;

namespace OrchardCore.ReverseProxy;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.ReverseProxy.ReverseProxyLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class ReverseProxyLocalizationSources
{
    /// <summary>The "Forwarded headers" card name.</summary>
    public static readonly LocalizationSource ForwardedHeaders = LocalizationSource.Create("Forwarded headers", typeof(ReverseProxyLocalizationSources),
        note: "Card name.");
}
