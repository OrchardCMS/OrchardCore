using OrchardCore.Localization;

namespace OrchardCore.Media;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Media.MediaLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class MediaLocalizationSources
{
    /// <summary>Gets the "Media" text.</summary>
    public static readonly LocalizationSource Media = LocalizationSource.Create("Media", typeof(MediaLocalizationSources));

    /// <summary>The "Media profiles" card name.</summary>
    public static readonly LocalizationSource MediaProfiles = LocalizationSource.Create("Media profiles", typeof(MediaLocalizationSources),
        note: "Card name.");

    /// <summary>The "Authentication" card name.</summary>
    public static readonly LocalizationSource Authentication = LocalizationSource.Create("Authentication", typeof(MediaLocalizationSources),
        note: "Card name.");

    /// <summary>The "Uploads" card name.</summary>
    public static readonly LocalizationSource Uploads = LocalizationSource.Create("Uploads", typeof(MediaLocalizationSources),
        note: "Card name.");

    /// <summary>The "Caching" card name.</summary>
    public static readonly LocalizationSource Caching = LocalizationSource.Create("Caching", typeof(MediaLocalizationSources),
        note: "Card name.");

    /// <summary>The "Assets" card name.</summary>
    public static readonly LocalizationSource Assets = LocalizationSource.Create("Assets", typeof(MediaLocalizationSources),
        note: "Card name.");

    /// <summary>The "Storage" card name.</summary>
    public static readonly LocalizationSource Storage = LocalizationSource.Create("Storage", typeof(MediaLocalizationSources),
        note: "Card name.");

    /// <summary>The "Image processing" card name.</summary>
    public static readonly LocalizationSource ImageProcessing = LocalizationSource.Create("Image processing", typeof(MediaLocalizationSources),
        note: "Card name.");

    /// <summary>The "Media types" card name.</summary>
    public static readonly LocalizationSource MediaTypes = LocalizationSource.Create("Media types", typeof(MediaLocalizationSources),
        note: "Card name.");
}
