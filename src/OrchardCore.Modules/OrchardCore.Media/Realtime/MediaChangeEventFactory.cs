using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Media.Endpoints.Api;
using OrchardCore.Media.ViewModels;

namespace OrchardCore.Media.Realtime;

/// <summary>
/// Builds the payload broadcast for a media change, with the added file so that the clients don't have to load the folder again.
/// </summary>
public sealed class MediaChangeEventFactory
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IContentTypeProvider _contentTypeProvider;
    private readonly IFileVersionProvider _fileVersionProvider;
    private readonly IServiceProvider _serviceProvider;

    public MediaChangeEventFactory(
        IHttpContextAccessor httpContextAccessor,
        IContentTypeProvider contentTypeProvider,
        IFileVersionProvider fileVersionProvider,
        IServiceProvider serviceProvider)
    {
        _httpContextAccessor = httpContextAccessor;
        _contentTypeProvider = contentTypeProvider;
        _fileVersionProvider = fileVersionProvider;
        _serviceProvider = serviceProvider;
    }

    /// <summary>
    /// Builds the payload of a change, where <paramref name="newPath"/> is the new path of a renamed file.
    /// </summary>
    public async Task<MediaChangedEvent> CreateAsync(string action, string path, string newPath, bool includeItem)
    {
        return new MediaChangedEvent
        {
            Action = action,
            Path = path,
            NewPath = newPath,
            Item = includeItem ? await CreateItemAsync(newPath ?? path) : null,
        };
    }

    private async Task<FileStoreEntryDto> CreateItemAsync(string path)
    {
        var httpContext = _httpContextAccessor.HttpContext;

        // The public URL is built from the 'PathBase' of the request, which has the prefix of the tenant.
        if (httpContext is null || string.IsNullOrEmpty(path))
        {
            return null;
        }

        // The file store creates the media event handlers, so it can't be injected in the constructor.
        var mediaFileStore = _serviceProvider.GetRequiredService<IMediaFileStore>();

        var entry = await mediaFileStore.GetFileInfoAsync(path);

        if (entry is null)
        {
            return null;
        }

        return MediaEndpointHelpers.CreateFileResult(
            entry,
            httpContext,
            _contentTypeProvider,
            _fileVersionProvider,
            mediaFileStore);
    }
}
