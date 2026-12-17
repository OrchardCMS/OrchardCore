namespace OrchardCore.ContentManagement.Routing;

public interface IAutorouteEntries
{
    Task<(bool found, AutorouteEntry entry)> TryGetEntryByPathAsync(string path);
    Task<(bool found, AutorouteEntry entry)> TryGetEntryByContentItemIdAsync(string contentItemId);
    Task UpdateEntriesAsync();
}
