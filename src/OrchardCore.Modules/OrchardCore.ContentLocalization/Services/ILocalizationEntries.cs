using OrchardCore.ContentLocalization.Models;

namespace OrchardCore.ContentLocalization.Services;

public interface ILocalizationEntries
{
    Task<(bool Found, LocalizationEntry Entry)> TryGetLocalizationAsync(string contentItemId);
    Task<IEnumerable<LocalizationEntry>> GetLocalizationsAsync(string localizationSet);
    Task UpdateEntriesAsync();
}
