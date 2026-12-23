namespace OrchardCore.Localization.Data;

/// <summary>
/// Stores the translations of data strings that are entered for the site. It is only registered when the Data
/// Localization feature is enabled.
/// </summary>
public interface IDataTranslationStore
{
    /// <summary>
    /// Moves the translations of a data localization context to another one, in all the cultures. To call when the name
    /// of the object that the context is built from changes, as the strings would otherwise lose their translations.
    /// </summary>
    /// <param name="context">The context to move the translations of.</param>
    /// <param name="newContext">The context to move the translations to, whose own translations are not replaced.</param>
    /// <param name="keepOriginals">Whether to copy the translations, when the context is still used by another object.</param>
    Task MoveContextAsync(string context, string newContext, bool keepOriginals = false);
}
