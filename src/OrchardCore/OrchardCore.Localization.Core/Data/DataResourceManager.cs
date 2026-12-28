using System.Globalization;
using Microsoft.Extensions.Caching.Memory;

namespace OrchardCore.Localization.Data;

/// <summary>
/// Provides the translations of data strings in each culture.
/// </summary>
/// <remarks>
/// The translations of a culture are the default translations of the PO files of the culture, the entries whose
/// context starts with <see cref="Constants.PortableObjectContextPrefix"/>, replaced by the translations of the
/// <see cref="IDataTranslationProvider"/>, which the site stores.
/// </remarks>
public class DataResourceManager
{
    private const string CacheKeyPrefix = "DataCultureDictionary-";

    private static readonly PluralizationRuleDelegate s_noPluralRule = n => 0;

    private readonly IDataTranslationProvider _translationProvider;
    private readonly IMemoryCache _cache;
    private readonly ILocalizationManager _localizationManager;

    /// <summary>
    /// Creates a new instance of <see cref="DataResourceManager"/> without default translations.
    /// </summary>
    /// <param name="translationProvider">The provider of the translations of the site.</param>
    /// <param name="cache">The <see cref="IMemoryCache"/>.</param>
    public DataResourceManager(IDataTranslationProvider translationProvider, IMemoryCache cache)
        : this(translationProvider, cache, null)
    {
    }

    /// <summary>
    /// Creates a new instance of <see cref="DataResourceManager"/>.
    /// </summary>
    /// <param name="translationProvider">The provider of the translations of the site.</param>
    /// <param name="cache">The <see cref="IMemoryCache"/>.</param>
    /// <param name="localizationManager">The <see cref="ILocalizationManager"/> loading the PO files that hold the
    /// default translations, or <c>null</c> for none.</param>
    public DataResourceManager(IDataTranslationProvider translationProvider, IMemoryCache cache, ILocalizationManager localizationManager)
    {
        _translationProvider = translationProvider;
        _cache = cache;
        _localizationManager = localizationManager;
    }

    public string GetString(string name, string context) => GetString(name, context, null);

    public string GetString(string name, string context, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNullOrEmpty(name, nameof(name));
        ArgumentNullException.ThrowIfNullOrEmpty(context, nameof(context));

        culture ??= CultureInfo.CurrentUICulture;

        string value = null;
        var dictionary = GetCultureDictionary(culture);


        if (dictionary != null)
        {
            var key = CultureDictionaryRecord.GetKey(name, context);

            value = dictionary[key];
        }

        return value;
    }

    /// <summary>
    /// Gets the translation of a data string that is shown when the site has no translation of its own in a culture.
    /// </summary>
    /// <param name="name">The data string.</param>
    /// <param name="context">The data localization context of the string.</param>
    /// <param name="culture">The culture.</param>
    /// <param name="tryParents">Whether to use the translations of the parent cultures, as the data localizer does when
    /// the site falls back to them.</param>
    /// <returns>
    /// The default translation of <paramref name="culture"/>, otherwise, when <paramref name="tryParents"/> is
    /// <c>true</c>, the translation of the closest parent culture, whether the site stores it or it is a default
    /// translation, or <c>null</c> when there is none.
    /// </returns>
    public string GetDefaultString(string name, string context, CultureInfo culture, bool tryParents)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentException.ThrowIfNullOrEmpty(context);
        ArgumentNullException.ThrowIfNull(culture);

        var value = GetDefaultTranslations(culture).GetDataTranslation(name, context);

        if (value is null && tryParents)
        {
            for (var parent = culture.Parent; !string.IsNullOrEmpty(parent.Name); parent = parent.Parent)
            {
                value = GetString(name, context, parent);

                if (value is not null)
                {
                    break;
                }
            }
        }

        return value;
    }

    public IDictionary<string, string> GetResources(CultureInfo culture, bool tryParents)
    {
        ArgumentNullException.ThrowIfNull(culture, nameof(culture));

        var currentCulture = culture;

        var resources = GetCultureDictionary(culture).Translations
            .ToDictionary(t => t.Key.ToString(), t => t.Value[0]);

        if (tryParents)
        {
            do
            {
                currentCulture = currentCulture.Parent;

                var currentResources = GetCultureDictionary(currentCulture).Translations
                    .ToDictionary(t => t.Key.ToString(), t => t.Value[0]);

                foreach (var translation in currentResources)
                {
                    if (!resources.Any(r => r.Key == translation.Key))
                    {
                        resources.Add(translation.Key, translation.Value);
                    }
                }
            } while (currentCulture != CultureInfo.InvariantCulture);
        }

        return resources;
    }

    private CultureDictionary GetCultureDictionary(CultureInfo culture)
    {
        var cachedDictionary = _cache.GetOrCreate(CacheKeyPrefix + culture.Name, k => new Lazy<CultureDictionary>(() =>
        {
            var dictionary = new CultureDictionary(culture.Name, s_noPluralRule);

            // The default translations come first, so that the translations of the site replace them.
            dictionary.MergeTranslations(GetDefaultTranslations(culture).GetDataTranslations());

            _translationProvider.LoadTranslations(culture.Name, dictionary);

            return dictionary;
        }, LazyThreadSafetyMode.ExecutionAndPublication));

        return cachedDictionary.Value;
    }

    private CultureDictionary GetDefaultTranslations(CultureInfo culture)
    {
        // The invariant culture has no PO files: the PO file location providers would list the files of every culture.
        if (_localizationManager is null || string.IsNullOrEmpty(culture.Name))
        {
            return new CultureDictionary(culture.Name, s_noPluralRule);
        }

        return _localizationManager.GetDictionary(culture);
    }
}
