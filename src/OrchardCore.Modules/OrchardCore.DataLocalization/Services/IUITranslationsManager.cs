using OrchardCore.DataLocalization.Models;
using OrchardCore.Localization;

namespace OrchardCore.DataLocalization.Services;

/// <summary>Validates and persists UI overrides for admin and automated translation workflows.</summary>
public interface IUITranslationsManager
{
    /// <summary>Gets the entries of the embedded localization catalogs, including untranslated entries and extracted metadata.</summary>
    IReadOnlyList<UILocalizationResource> GetResources();

    /// <summary>Gets the stored overrides of a culture.</summary>
    /// <param name="culture">The configured culture.</param>
    Task<IReadOnlyList<UITranslation>> GetTranslationsAsync(string culture);

    /// <summary>
    /// Gets the Orchard Core plural rule of a culture, describing its forms and their example counts. It takes precedence
    /// over the plural rules of the localization files, and cultures without a rule use the English one.
    /// </summary>
    /// <param name="culture">The configured culture.</param>
    PluralRuleDescriptor GetPluralRule(string culture);

    /// <summary>
    /// Gets the translations used when an entry of a culture has no override: those of the localization files of the culture,
    /// or, when the site falls back to parent cultures, those of a parent culture, including its overrides.
    /// Plural entries have a value per plural form of the culture, see <see cref="GetPluralRule(string)"/>.
    /// </summary>
    /// <param name="culture">The configured culture.</param>
    IReadOnlyDictionary<(string Context, string Key), string[]> GetFallbackTranslations(string culture);

    /// <summary>Validates a batch against the embedded catalogs and saves it atomically. Empty values remove overrides.</summary>
    /// <param name="culture">The configured culture.</param>
    /// <param name="translations">The updates, identified by context and key.</param>
    Task UpdateAsync(string culture, IEnumerable<UITranslation> translations);

    /// <summary>Validates and imports a file atomically. Entries without translations remove their overrides.</summary>
    /// <param name="culture">The configured culture.</param>
    /// <param name="format">The file format, identified by its extension, e.g. <c>po</c>.</param>
    /// <param name="reader">The file reader.</param>
    Task ImportAsync(string culture, string format, TextReader reader);

    /// <summary>Exports the overrides of a culture.</summary>
    /// <param name="culture">The configured culture.</param>
    /// <param name="format">The file format, identified by its extension, e.g. <c>po</c>.</param>
    /// <param name="writer">The file writer.</param>
    Task ExportAsync(string culture, string format, TextWriter writer);
}
