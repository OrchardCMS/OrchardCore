using GraphQL;
using GraphQL.Types;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using OrchardCore.Apis.GraphQL;
using OrchardCore.Apis.GraphQL.Resolvers;
using OrchardCore.ContentManagement.GraphQL.Options;
using OrchardCore.FileStorage;
using OrchardCore.Media.Services;

namespace OrchardCore.Media.GraphQL;

public sealed class MediaAssetQuery : ISchemaBuilder
{
    private readonly GraphQLContentOptions _graphQLContentOptions;

    internal readonly IStringLocalizer S;

    public MediaAssetQuery(
        IStringLocalizer<MediaAssetQuery> localizer,
        IOptions<GraphQLContentOptions> graphQLContentOptions)
    {
        S = localizer;
        _graphQLContentOptions = graphQLContentOptions.Value;
    }

    public Task<string> GetIdentifierAsync() => Task.FromResult(string.Empty);

    public Task BuildAsync(ISchema schema)
    {
        if (_graphQLContentOptions.IsHiddenByDefault("MediaAssets"))
        {
            return Task.CompletedTask;
        }

        var field = new FieldType
        {
            Name = "MediaAssets",
            Description = S["Media assets are items that are part of your media library."],
            Type = typeof(ListGraphType<MediaAssetObjectType>),
            Arguments = new QueryArguments(
                new QueryArgument<StringGraphType>
                {
                    Name = "path",
                    Description = S["Media asset path."],
                },
                new QueryArgument<BooleanGraphType>
                {
                    Name = "includeSubDirectories",
                    Description = S["Whether to get the assets from just the top directory or from all sub-directories as well."],
                }
            ),
            Resolver = new LockedAsyncFieldResolver<IEnumerable<IFileStoreEntry>>(ResolveAsync),
        };

        schema.Query.AddField(field);

        return Task.CompletedTask;
    }

    private async ValueTask<IEnumerable<IFileStoreEntry>> ResolveAsync(IResolveFieldContext resolveContext)
    {
        var mediaFileStore = resolveContext.RequestServices.GetService<IMediaFileStore>();

        var path = resolveContext.GetArgument("path", string.Empty);
        var includeSubDirectories = resolveContext.GetArgument("includeSubDirectories", false);

        var allFiles = mediaFileStore.GetDirectoryContentAsync(path, includeSubDirectories);

        if (!includeSubDirectories)
        {
            allFiles = allFiles.Where(x => !x.IsDirectory);
        }

        return await FilterViewableEntriesAsync(resolveContext, mediaFileStore, allFiles);
    }

    /// <summary>
    /// Keeps the entries whose folder the current user can view, as decided when their files are requested by URL.
    /// </summary>
    private static async Task<IEnumerable<IFileStoreEntry>> FilterViewableEntriesAsync(
        IResolveFieldContext context,
        IMediaFileStore mediaFileStore,
        IAsyncEnumerable<IFileStoreEntry> entries)
    {
        var usersFolder = mediaFileStore.NormalizePath(
            context.RequestServices.GetRequiredService<IOptions<MediaOptions>>().Value.AssetsUsersFolder);

        // Authorizing a path can call the file store and the database, so it's done once per folder.
        var authorizedPaths = new Dictionary<string, bool>(StringComparer.Ordinal);
        var viewableEntries = new List<IFileStoreEntry>();

        await foreach (var entry in entries.WithCancellation(context.CancellationToken))
        {
            var path = mediaFileStore.NormalizePath(entry.Path);

            if (!entry.IsDirectory)
            {
                var folder = path[..Math.Max(path.LastIndexOf('/'), 0)];

                // Any user with own media can view the users folder itself, but not a file that is directly in it.
                if (!string.Equals(folder, usersFolder, StringComparison.OrdinalIgnoreCase))
                {
                    path = folder;
                }
            }

            if (!authorizedPaths.TryGetValue(path, out var isAuthorized))
            {
                isAuthorized = await IsViewableAsync(context, mediaFileStore, usersFolder, path);
                authorizedPaths[path] = isAuthorized;
            }

            if (isAuthorized)
            {
                viewableEntries.Add(entry);
            }
        }

        return viewableEntries;
    }

    private static async Task<bool> IsViewableAsync(
        IResolveFieldContext context,
        IMediaFileStore mediaFileStore,
        string usersFolder,
        string path)
    {
        var authorizationService = context.RequestServices.GetRequiredService<IAuthorizationService>();

        if (context.RequestServices.IsSecureMediaEnabled())
        {
            return await authorizationService.AuthorizeAsync(context.User, MediaPermissions.ViewMedia, (object)path);
        }

        // Without secure media, the files are public. Only the folders of the users and of the attached media fields aren't listed,
        // as their names aren't meant to be known, unless the user can manage them.
        var mediaFieldsFolder = mediaFileStore.NormalizePath(
            context.RequestServices.GetRequiredService<AttachedMediaFieldFileService>().MediaFieldsFolder);

        var resolvedPath = await mediaFileStore.ResolveAuthorizedPathAsync(path);

        if (!IsInFolder(resolvedPath, usersFolder) && !IsInFolder(resolvedPath, mediaFieldsFolder))
        {
            return true;
        }

        return await authorizationService.AuthorizeAsync(context.User, MediaPermissions.ManageMediaFolder, (object)resolvedPath);
    }

    private static bool IsInFolder(string path, string folder)
    {
        return (path + '/').StartsWith(folder + '/', StringComparison.OrdinalIgnoreCase);
    }
}
