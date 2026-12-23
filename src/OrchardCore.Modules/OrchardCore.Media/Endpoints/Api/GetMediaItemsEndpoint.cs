using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Options;
using OrchardCore.Media.Services;
using OrchardCore.Media.ViewModels;

namespace OrchardCore.Media.Endpoints.Api;

public static class GetMediaItemsEndpoint
{
    public static IEndpointRouteBuilder AddGetMediaItemsEndpoint(this IEndpointRouteBuilder builder)
    {
        builder.MapGet("api/media/GetMediaItems", HandleAsync)
            .WithName("ApiGetMediaItems")
            .WithTags("MediaApi")
            .DisableAntiforgery()
            .Produces<IEnumerable<FileStoreEntryDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return builder;
    }

    [Authorize(Policy = MediaApiConstants.AuthorizationPolicyName)]
    private static async Task<IResult> HandleAsync(
        HttpContext httpContext,
        IAuthorizationService authorizationService,
        IMediaFileStore mediaFileStore,
        IContentTypeProvider contentTypeProvider,
        IFileVersionProvider fileVersionProvider,
        IOptions<MediaOptions> options,
        string path,
        string extensions)
    {
        if (string.IsNullOrEmpty(path))
        {
            path = string.Empty;
        }

        if (!await authorizationService.AuthorizeAsync(httpContext.User, MediaPermissions.ManageMedia)
            || !await authorizationService.AuthorizeAsync(httpContext.User, MediaPermissions.ManageMediaFolder, (object)path))
        {
            return httpContext.ApiForbidProblem();
        }

        // Only check directory existence for non-root paths (root always exists).
        if (path.Length > 0 && await mediaFileStore.GetDirectoryInfoAsync(path) == null)
        {
            return httpContext.ApiNotFoundProblem();
        }

        var canUploadRestrictedMedia = await authorizationService.AuthorizeAsync(
            httpContext.User,
            MediaPermissions.UploadRestrictedMedia);
        var allowedExtensions = MediaEndpointHelpers.GetRequestedExtensions(
            options.Value,
            extensions,
            canUploadRestrictedMedia);
        var filterByExtensions = !string.IsNullOrWhiteSpace(extensions);

        var allowed = new List<FileStoreEntryDto>();

        if (path.Length == 0 && !await MediaEndpointHelpers.CanListRootFilesAsync(authorizationService, httpContext.User, httpContext.RequestServices))
        {
            return TypedResults.Ok(allowed);
        }

        await foreach (var entry in mediaFileStore.GetFilesAsync(path))
        {
            if (!filterByExtensions || allowedExtensions.Contains(Path.GetExtension(entry.Path)))
            {
                allowed.Add(MediaEndpointHelpers.CreateFileResult(entry, httpContext, contentTypeProvider, fileVersionProvider, mediaFileStore));
            }
        }

        return TypedResults.Ok(allowed);
    }
}
