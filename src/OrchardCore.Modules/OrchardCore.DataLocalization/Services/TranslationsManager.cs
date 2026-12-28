using Microsoft.Extensions.Caching.Memory;
using OrchardCore.DataLocalization.Models;
using OrchardCore.Documents;
using OrchardCore.Localization.Data;

namespace OrchardCore.DataLocalization.Services;

public class TranslationsManager : ITranslationsManager, IDataTranslationStore
{
    // Cache key prefix used by DataResourceManager for data localizations.
    private const string DataCultureDictionaryCacheKeyPrefix = "DataCultureDictionary-";

    private readonly IDocumentManager<TranslationsDocument> _documentManager;
    private readonly IMemoryCache _memoryCache;

    public TranslationsManager(
        IDocumentManager<TranslationsDocument> documentManager,
        IMemoryCache memoryCache)
    {
        _documentManager = documentManager;
        _memoryCache = memoryCache;
    }

    public Task<TranslationsDocument> LoadTranslationsDocumentAsync() => _documentManager.GetOrCreateMutableAsync();

    public Task<TranslationsDocument> GetTranslationsDocumentAsync() => _documentManager.GetOrCreateImmutableAsync();

    public async Task RemoveTranslationAsync(string name)
    {
        var document = await LoadTranslationsDocumentAsync();

        document.Translations.Remove(name);

        await _documentManager.UpdateAsync(document);

        // Clear the culture dictionary cache to apply the changes.
        ClearCultureDictionaryCache(name);
    }

    public async Task UpdateTranslationAsync(string name, IEnumerable<Translation> translations)
    {
        var document = await LoadTranslationsDocumentAsync();

        document.Translations[name] = translations;

        await _documentManager.UpdateAsync(document);

        // Clear the culture dictionary cache to apply the changes.
        ClearCultureDictionaryCache(name);
    }

    /// <inheritdoc/>
    public async Task MoveContextAsync(string context, string newContext, bool keepOriginals = false)
    {
        ArgumentException.ThrowIfNullOrEmpty(context);
        ArgumentException.ThrowIfNullOrEmpty(newContext);

        var document = await LoadTranslationsDocumentAsync();

        // Each update replaces the translations of a culture in the document.
        foreach (var (culture, translations) in document.Translations.ToArray())
        {
            // Contexts and keys are compared like in the translation editor, ignoring the case.
            var originals = translations.Where(t => string.Equals(t.Context, context, StringComparison.OrdinalIgnoreCase)).ToArray();

            if (originals.Length == 0)
            {
                continue;
            }

            var updated = keepOriginals ? translations.ToList() : translations.Except(originals).ToList();
            var existingKeys = updated
                .Where(t => string.Equals(t.Context, newContext, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(t.Value))
                .Select(t => t.Key)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var moved = originals.Where(t => !existingKeys.Contains(t.Key)).ToArray();

            // A blank value is no translation, so it doesn't prevent one from being moved.
            var movedKeys = moved.Select(t => t.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
            updated.RemoveAll(t => string.Equals(t.Context, newContext, StringComparison.OrdinalIgnoreCase) && movedKeys.Contains(t.Key));
            updated.AddRange(moved.Select(t => new Translation { Context = newContext, Key = t.Key, Value = t.Value }));

            await UpdateTranslationAsync(culture, updated);
        }
    }

    private void ClearCultureDictionaryCache(string cultureName)
    {
        _memoryCache.Remove(DataCultureDictionaryCacheKeyPrefix + cultureName);
    }
}
