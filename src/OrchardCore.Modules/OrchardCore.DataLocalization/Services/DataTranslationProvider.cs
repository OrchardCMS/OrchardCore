using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Localization;
using OrchardCore.Localization.Data;

namespace OrchardCore.DataLocalization.Services;

public class DataTranslationProvider : IDataTranslationProvider
{
    private readonly IServiceScopeFactory _scopeFactory;

    public DataTranslationProvider(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    /// <inheritdoc/>
    public void LoadTranslations(string cultureName, CultureDictionary dictionary)
    {
        using var scope = _scopeFactory.CreateScope();
        var translationsManager = scope.ServiceProvider.GetService<TranslationsManager>();

        var translationsDocument = translationsManager.GetTranslationsDocumentAsync().Result;

        if (translationsDocument.Translations.TryGetValue(cultureName, out var translations))
        {
            // A blank value, such as one imported by a recipe, is no translation: it doesn't replace the default one.
            var records = translations
                .Where(t => !string.IsNullOrWhiteSpace(t.Key) && !string.IsNullOrWhiteSpace(t.Value))
                .Select(t => new CultureDictionaryRecord(t.Key, t.Context, [t.Value]));

            dictionary.MergeTranslations(records);
        }
    }
}
