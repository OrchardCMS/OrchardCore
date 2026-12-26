using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Options;
using OrchardCore.DataLocalization.Models;
using OrchardCore.Documents;
using OrchardCore.Localization;

namespace OrchardCore.DataLocalization.Services;

/// <summary>Manages catalog-validated UI overrides using Orchard's versioned document storage.</summary>
internal sealed partial class UITranslationsManager : IUITranslationsManager
{
    // Add a format here to support it for import and export.
    private static readonly IUITranslationsFormat[] _formats = [new PortableObjectFormat()];

    private readonly IDocumentManager<UITranslationsDocument> _documents;
    private readonly UILocalizationCatalog _catalog;
    private readonly ILocalizationService _localization;
    private readonly ILocalizationManager _localizationManager;
    private readonly UITranslationProvider _translationProvider;
    private readonly bool _fallBackToParentCultures;

    public UITranslationsManager(
        IDocumentManager<UITranslationsDocument> documents,
        UILocalizationCatalog catalog,
        ILocalizationService localization,
        ILocalizationManager localizationManager,
        UITranslationProvider translationProvider,
        IOptions<RequestLocalizationOptions> requestLocalizationOptions)
    {
        _documents = documents;
        _catalog = catalog;
        _localization = localization;
        _localizationManager = localizationManager;
        _translationProvider = translationProvider;
        _fallBackToParentCultures = requestLocalizationOptions.Value.FallBackToParentUICultures;
    }

    /// <inheritdoc />
    public IReadOnlyList<UILocalizationResource> GetResources() => _catalog.GetResources();

    /// <inheritdoc />
    public async Task<IReadOnlyList<UITranslation>> GetTranslationsAsync(string culture)
    {
        var document = await _documents.GetOrCreateImmutableAsync();
        return document.Translations.GetValueOrDefault(culture) ?? [];
    }

    /// <inheritdoc />
    public PluralRuleDescriptor GetPluralRule(string culture)
        => DefaultPluralRuleProvider.TryGetRuleDescriptor(CultureInfo.GetCultureInfo(culture), out var descriptor)
            ? descriptor
            // Like the localization manager, which uses the English rule when no provider has one.
            : DefaultPluralRuleProvider.Rules.First(rule => rule.Cultures.Contains("en"));

    /// <inheritdoc />
    public IReadOnlyDictionary<(string Context, string Key), string[]> GetFallbackTranslations(string culture)
    {
        var forms = GetPluralRule(culture).Forms;
        var cultureInfo = CultureInfo.GetCultureInfo(culture);
        var dictionaries = new List<CultureDictionary>
        {
            _translationProvider.GetFallback(_localizationManager.GetDictionary(cultureInfo)),
        };

        // Like the localizer, falls back to the parent cultures when enabled, including their overrides.
        for (var value = cultureInfo.Parent; _fallBackToParentCultures && value != CultureInfo.InvariantCulture; value = value.Parent)
        {
            dictionaries.Add(_localizationManager.GetDictionary(value));
        }

        var result = new Dictionary<(string Context, string Key), string[]>();
        foreach (var resource in _catalog.GetResources())
        {
            if (result.ContainsKey((resource.Context, resource.Key)))
            {
                continue;
            }

            var values = dictionaries.Select(dictionary => GetFallback(dictionary, resource, forms)).FirstOrDefault(value => value != null);
            if (values != null)
            {
                result[(resource.Context, resource.Key)] = values;
            }
        }

        return result;
    }

    private static string[] GetFallback(CultureDictionary dictionary, UILocalizationResource resource, IReadOnlyList<PluralFormDescriptor> forms)
    {
        // Like the localizer, falls back to the entry without context.
        foreach (var context in string.IsNullOrEmpty(resource.Context) ? [null] : new[] { resource.Context, null })
        {
            var key = CultureDictionaryRecord.GetKey(resource.Key, context);
            if (!dictionary.Translations.TryGetValue(key, out var translations) || translations == null || translations.Length == 0)
            {
                continue;
            }

            if (resource.Plural == null)
            {
                return string.IsNullOrEmpty(translations[0]) ? null : [translations[0]];
            }

            // Maps the forms of the localization file, which may have another plural rule, to the forms of the culture.
            var rule = dictionary.GetPluralRule(key);
            var values = forms
                .Select(form => translations.ElementAtOrDefault(form.Examples.Count == 0 ? form.Index : rule(form.Examples[0])) ?? string.Empty)
                .ToArray();

            return values.All(string.IsNullOrEmpty) ? null : values;
        }

        return null;
    }

    /// <inheritdoc />
    public async Task UpdateAsync(string culture, IEnumerable<UITranslation> translations)
    {
        culture = await ValidateCultureAsync(culture);
        ArgumentNullException.ThrowIfNull(translations);
        var updates = translations.ToArray();
        var resources = _catalog.GetResources().GroupBy(resource => (resource.Context, resource.Key))
            .ToDictionary(group => group.Key, group => group.First());
        var formCount = GetPluralRule(culture).FormCount;
        var keys = new HashSet<(string Context, string Key)>();
        foreach (var update in updates)
        {
            if (update == null || update.Context == null || update.Key == null || update.Values == null ||
                !keys.Add((update.Context, update.Key)) || !resources.TryGetValue((update.Context, update.Key), out var resource))
            {
                throw new ArgumentException("Every override must identify a unique entry in the embedded catalogs.", nameof(translations));
            }

            if (!string.Equals(update.Plural, resource.Plural, StringComparison.Ordinal))
            {
                throw new ArgumentException("The plural source must match the embedded catalog.", nameof(translations));
            }

            if (update.Values.Length == 0)
            {
                continue;
            }

            var expected = resource.Plural == null ? 1 : formCount;
            if (update.Values.Length != expected || update.Values.Any(string.IsNullOrEmpty))
            {
                throw new ArgumentException("Supply every required plural form, or remove the entire override.", nameof(translations));
            }

            // Braces are also the interpolation delimiters of client templates, such as the Vue templates in Razor views.
            if (update.Values.Any(value => value.Contains("{{", StringComparison.Ordinal)) &&
                !resource.Key.Contains("{{", StringComparison.Ordinal) && resource.Plural?.Contains("{{", StringComparison.Ordinal) != true)
            {
                throw new ArgumentException("The translation can't contain '{{', as the source doesn't.", nameof(translations));
            }

            // Localizers format every string that is a valid format, even without arguments (e.g. HTML localizers).
            var keyArgumentCount = GetArgumentCount(resource.Key);
            var pluralArgumentCount = resource.Plural == null ? 0 : GetArgumentCount(resource.Plural);
            if (keyArgumentCount != null && pluralArgumentCount != null)
            {
                var argumentCount = Math.Max(keyArgumentCount.Value, pluralArgumentCount.Value);
                var sourceFormats = GetArgumentFormats(resource.Key).Concat(GetArgumentFormats(resource.Plural)).ToHashSet(StringComparer.Ordinal);
                foreach (var value in update.Values)
                {
                    if (GetArgumentCount(value) is not { } valueArgumentCount)
                    {
                        throw new ArgumentException("The translation is not a valid format string.", nameof(translations));
                    }

                    if (valueArgumentCount > argumentCount)
                    {
                        throw new ArgumentException("The translation references a format argument not present in the source.", nameof(translations));
                    }

                    // Another format can be invalid for the type of the argument, or produce a very long text, when it's rendered.
                    if (!GetArgumentFormats(value).All(sourceFormats.Contains))
                    {
                        throw new ArgumentException("The translation uses an alignment or a format specifier not present in the source.", nameof(translations));
                    }
                }
            }
        }

        var document = await _documents.GetOrCreateMutableAsync();
        if (!document.Translations.TryGetValue(culture, out var existing))
        {
            existing = [];
            document.Translations[culture] = existing;
        }

        foreach (var update in updates)
        {
            existing.RemoveAll(translation => translation.Context == update.Context && translation.Key == update.Key);
            if (update.Values.Length > 0)
            {
                existing.Add(new UITranslation
                {
                    Context = update.Context,
                    Key = update.Key,
                    Plural = update.Plural,
                    Values = update.Values.ToArray(),
                });
            }
        }

        if (existing.Count == 0)
        {
            document.Translations.Remove(culture);
        }

        await _documents.UpdateAsync(document);
    }

    /// <inheritdoc />
    public Task ImportAsync(string culture, string format, TextReader reader)
    {
        var translations = GetFormat(format).Read(reader).ToArray();
        if (translations.Length == 0)
        {
            throw new ArgumentException("The file contains no translation entries.", nameof(reader));
        }

        return UpdateAsync(culture, translations);
    }

    /// <inheritdoc />
    public async Task ExportAsync(string culture, string format, TextWriter writer)
    {
        var exporter = GetFormat(format);
        culture = await ValidateCultureAsync(culture);
        exporter.Write(writer, culture, await GetTranslationsAsync(culture));
    }

    private static IUITranslationsFormat GetFormat(string format)
        => _formats.FirstOrDefault(value => string.Equals(value.Extension, format, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException("The file format is not supported.", nameof(format));

    private static int? GetArgumentCount(string format)
    {
        try
        {
            return CompositeFormat.Parse(format).MinimumArgumentCount;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    // The placeholders with an alignment or a format specifier, e.g. '{0,10}' or '{0:N1}'.
    private static IEnumerable<string> GetArgumentFormats(string format)
        => string.IsNullOrEmpty(format) ? [] : ArgumentFormatRegex().Matches(format).Select(match => match.Value);

    [GeneratedRegex(@"\{\d+\s*[,:][^{}]*\}")]
    private static partial Regex ArgumentFormatRegex();

    private async Task<string> ValidateCultureAsync(string culture)
    {
        var cultures = await _localization.GetSupportedCulturesAsync();
        return cultures.FirstOrDefault(value => string.Equals(value, culture, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException("Select a configured supported culture.", nameof(culture));
    }
}
