using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.FileStorage;
using OrchardCore.Security;

namespace OrchardCore.Media.Services;

/// <summary>
/// Checks if the user has related permission to manage the path resource which is passed from AuthorizationHandler.
/// </summary>
public sealed class ManageMediaFolderAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IMediaFileStore _fileStore;
    private readonly IUserAssetFolderNameProvider _userAssetFolderNameProvider;

    private readonly char _pathSeparator;
    private readonly string _mediaFieldsFolder;
    private readonly string _usersFolder;

    public ManageMediaFolderAuthorizationHandler(IServiceProvider serviceProvider,
        AttachedMediaFieldFileService attachedMediaFieldFileService,
        IMediaFileStore fileStore,
        IOptions<MediaOptions> options,
        IUserAssetFolderNameProvider userAssetFolderNameProvider)
    {
        _serviceProvider = serviceProvider;
        _fileStore = fileStore;
        _userAssetFolderNameProvider = userAssetFolderNameProvider;

        _pathSeparator = _fileStore.Combine("a", "b").Contains('/') ? '/' : '\\';
        _mediaFieldsFolder = EnsureTrailingSlash(attachedMediaFieldFileService.MediaFieldsFolder);
        _usersFolder = EnsureTrailingSlash(options.Value.AssetsUsersFolder);
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (context.HasSucceeded)
        {
            // This handler is not revoking any pre-existing grants.
            return;
        }

        if (requirement.Permission.Name != MediaPermissions.ManageMediaFolder.Name)
        {
            return;
        }

        if (context.Resource is not string resourcePath)
        {
            return;
        }

        var path = await _fileStore.ResolveAuthorizedPathAsync(resourcePath);

        // The reserved folders are matched without regard to case, as a case-insensitive file system resolves a path such as
        // '_USERS/...' or 'MediaFields/...' to the same folder, while keeping the casing of the request. The own folder of the user
        // is matched with its exact casing, so that a differently cased path is handled as the folder of another user. The token of
        // an application may have no user folder: an absent name must not turn the whole users folder into the caller's own folder.
        var userFolderName = _userAssetFolderNameProvider.GetUserAssetFolderName(context.User);
        var isOwnFolder = false;

        if (!string.IsNullOrEmpty(userFolderName))
        {
            var userOwnFolder = EnsureTrailingSlash(_fileStore.Combine(_usersFolder, userFolderName));

            isOwnFolder = IsAuthorizedFolder(userOwnFolder, path, StringComparison.Ordinal) ||
                IsDescendantOfAuthorizedFolder(userOwnFolder, path, StringComparison.Ordinal);
        }

        var permission = MediaPermissions.ManageMedia;

        // Handle attached media field folder.
        if (IsAuthorizedFolder(_mediaFieldsFolder, path, StringComparison.OrdinalIgnoreCase) ||
            IsDescendantOfAuthorizedFolder(_mediaFieldsFolder, path, StringComparison.OrdinalIgnoreCase))
        {
            permission = MediaPermissions.ManageAttachedMediaFieldsFolder;
        }

        if (IsAuthorizedFolder(_usersFolder, path, StringComparison.OrdinalIgnoreCase) || isOwnFolder)
        {
            permission = MediaPermissions.ManageOwnMedia;
        }

        if (IsDescendantOfAuthorizedFolder(_usersFolder, path, StringComparison.OrdinalIgnoreCase) && !isOwnFolder)
        {
            permission = MediaPermissions.ManageOthersMedia;
        }

        // Lazy load to prevent circular dependencies.
        var authorizationService = _serviceProvider.GetService<IAuthorizationService>();

        if (await authorizationService.AuthorizeAsync(context.User, permission))
        {
            // Check if viewing is allowed for this folder, if secure media is also enabled. The resolved path is passed, so that
            // the view handler authorizes the same path, and a canonical path isn't resolved against the file store again.
            if (!_serviceProvider.IsSecureMediaEnabled() ||
                await authorizationService.AuthorizeAsync(context.User, MediaPermissions.ViewMedia, (object)path))
            {
                context.Succeed(requirement);
            }
        }
    }

    private bool IsAuthorizedFolder(string authorizedFolder, string childPath, StringComparison comparison)
    {
        // Ensure end trailing slash.
        childPath = EnsureTrailingSlash(childPath);

        return childPath.Equals(authorizedFolder, comparison);
    }

    private bool IsDescendantOfAuthorizedFolder(string authorizedFolder, string childPath, StringComparison comparison)
    {
        return _fileStore.NormalizePath(childPath).StartsWith(authorizedFolder, comparison);
    }

    private string EnsureTrailingSlash(string path)
        => _fileStore.NormalizePath(path) + _pathSeparator;
}
