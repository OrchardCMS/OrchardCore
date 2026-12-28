namespace OrchardCore.Localization.Data;

/// <summary>
/// Reads the default translations of data strings from a <see cref="CultureDictionary"/> loaded from PO files, the
/// entries whose context starts with <see cref="Constants.PortableObjectContextPrefix"/>.
/// </summary>
public static class CultureDictionaryDataExtensions
{
    /// <summary>
    /// Gets the default translation of a data string.
    /// </summary>
    /// <param name="dictionary">The dictionary loaded from the PO files of a culture.</param>
    /// <param name="name">The data string.</param>
    /// <param name="context">The data localization context of the string, such as <c>Content Types</c>.</param>
    /// <returns>The translation, or <c>null</c> when the dictionary has none.</returns>
    public static string GetDataTranslation(this CultureDictionary dictionary, string name, string context)
    {
        ArgumentNullException.ThrowIfNull(dictionary);
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentException.ThrowIfNullOrEmpty(context);

        var key = CultureDictionaryRecord.GetKey(name, Constants.PortableObjectContextPrefix + context);

        return dictionary.Translations.TryGetValue(key, out var translations) && translations.Length > 0
            ? translations[0]
            : null;
    }

    /// <summary>
    /// Gets the default translations of data strings, with their data localization context.
    /// </summary>
    /// <param name="dictionary">The dictionary loaded from the PO files of a culture.</param>
    /// <returns>A record for each translation, whose context has no <see cref="Constants.PortableObjectContextPrefix"/>.</returns>
    public static IEnumerable<CultureDictionaryRecord> GetDataTranslations(this CultureDictionary dictionary)
    {
        ArgumentNullException.ThrowIfNull(dictionary);

        foreach (var (key, translations) in dictionary.Translations)
        {
            if (key.Context is not { } context ||
                context.Length <= Constants.PortableObjectContextPrefix.Length ||
                !context.StartsWith(Constants.PortableObjectContextPrefix, StringComparison.Ordinal) ||
                translations.Length == 0)
            {
                continue;
            }

            yield return new CultureDictionaryRecord(key.MessageId, context[Constants.PortableObjectContextPrefix.Length..], [translations[0]]);
        }
    }
}
