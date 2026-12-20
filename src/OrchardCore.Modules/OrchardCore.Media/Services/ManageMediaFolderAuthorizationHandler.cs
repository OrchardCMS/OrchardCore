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

        var userOwnFolder = EnsureTrailingSlash(
            _fileStore.Combine(_usersFolder, _userAssetFolderNameProvider.GetUserAssetFolderName(context.User)));

        var permission = MediaPermissions.ManageMedia;

        // The users and attached media fields folders are matched ignoring case, as the view handler does: on a
        // case-insensitive file system a path that differs from them only by case is stored in these folders, and the
        // resolved path keeps the casing of the request. Requiring the permissions of these folders for such a path is
        // never more permissive than 'ManageMedia', which every one of them implies, even on a case-sensitive store
        // where the path is another folder.
        // The own folder of the user is matched with its exact casing: matching it ignoring case would grant
        // 'ManageOwnMedia' instead of 'ManageOthersMedia' for a folder of another user whose name differs only by case
        // on a case-sensitive store. A case variant of the own folder is therefore authorized as the folder of another user.

        // Handle attached media field folder.
        if (IsAuthorizedFolder(_mediaFieldsFolder, path, StringComparison.OrdinalIgnoreCase) ||
            IsDescendantOfAuthorizedFolder(_mediaFieldsFolder, path, StringComparison.OrdinalIgnoreCase))
        {
            permission = MediaPermissions.ManageAttachedMediaFieldsFolder;
        }

        var isOwnFolder = IsAuthorizedFolder(userOwnFolder, path, StringComparison.Ordinal) ||
            IsDescendantOfAuthorizedFolder(userOwnFolder, path, StringComparison.Ordinal);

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
            // Check if viewing is allowed for this folder, if secure media is also enabled.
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
        => _fileStore.NormalizePath(childPath).StartsWith(authorizedFolder, comparison);

    private string EnsureTrailingSlash(string path)
        => _fileStore.NormalizePath(path) + _pathSeparator;
}
