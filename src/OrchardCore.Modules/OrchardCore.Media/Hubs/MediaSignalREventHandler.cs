using Microsoft.AspNetCore.SignalR;
using OrchardCore.Media.Events;
using OrchardCore.Media.Realtime;

namespace OrchardCore.Media.Hubs;

public class MediaSignalREventHandler : IMediaEventHandler
{
    private readonly IHubContext<MediaHub> _hubContext;
    private readonly MediaChangeEventFactory _eventFactory;

    public MediaSignalREventHandler(IHubContext<MediaHub> hubContext, MediaChangeEventFactory eventFactory)
    {
        _hubContext = hubContext;
        _eventFactory = eventFactory;
    }

    public Task MediaDeletedFileAsync(MediaDeletedContext context)
        => SendAsync("fileDeleted", context.Path);

    public Task MediaDeletedDirectoryAsync(MediaDeletedContext context)
        => SendAsync("directoryDeleted", context.Path);

    public async Task MediaMovedAsync(MediaMoveContext context)
    {
        if (GetParentFolderPath(context.OldPath) == GetParentFolderPath(context.NewPath))
        {
            await SendAsync("fileMoved", context.OldPath, context.NewPath, includeItem: true);

            return;
        }

        // The viewers of a folder are only authorized for that folder, so a file moved to another folder is a deletion for the
        // viewers of its former folder, and a new file for the viewers of the other one.
        await SendAsync("fileDeleted", context.OldPath);
        await SendAsync("fileUploaded", context.NewPath, includeItem: true);
    }

    public Task MediaCreatedDirectoryAsync(MediaCreatedContext context)
        => SendAsync("directoryCreated", context.Path);

    public Task MediaCreatedFileAsync(MediaCreatedContext context)
        => SendAsync("fileUploaded", context.Path, includeItem: true);

    // Copying a file only changes the folder of the copy.
    public Task MediaCopiedFileAsync(MediaMoveContext context)
        => SendAsync("fileCopied", context.NewPath, includeItem: true);

    private async Task SendAsync(string action, string path, string newPath = null, bool includeItem = false)
    {
        // The entry is resolved once here, so that the clients update their list without loading the folder again.
        var message = await _eventFactory.CreateAsync(action, path, newPath, includeItem);

        // Clients subscribe to the folder they are viewing, so an event is sent to the group of the parent folder, e.g. a file
        // at "/folder/img.jpg" notifies the viewers of "/folder".
        await _hubContext.Clients
            .Group(MediaHub.GetFolderGroupName(GetParentFolderPath(path)))
            .SendAsync("MediaChanged", message);
    }

    private static string GetParentFolderPath(string path)
    {
        var normalized = path.Replace('\\', '/').TrimEnd('/');
        var lastSlash = normalized.LastIndexOf('/');

        // Path is already at the root level (e.g. "/file.jpg" or "file.jpg").
        return lastSlash <= 0 ? string.Empty : normalized[..lastSlash];
    }
}
