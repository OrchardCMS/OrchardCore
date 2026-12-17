namespace OrchardCore.ContentManagement.Routing;

public interface IAutorouteEntries
{
    Task<(bool Found, AutorouteEntry Entry)> TryGetEntryByPathAsync(string path);
    Task<(bool Found, AutorouteEntry Entry)> TryGetEntryByContentItemIdAsync(string contentItemId);
    Task UpdateEntriesAsync();
}
