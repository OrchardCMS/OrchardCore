using OrchardCore.ContentLocalization.Models;

namespace OrchardCore.ContentLocalization.Services;

public interface ILocalizationEntries
{
    Task<(bool found, LocalizationEntry entry)> TryGetLocalizationAsync(string contentItemId);
    Task<IEnumerable<LocalizationEntry>> GetLocalizationsAsync(string localizationSet);
    Task UpdateEntriesAsync();
}
