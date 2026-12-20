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
    private readonly AttachedMediaFieldFileService _attachedMediaFieldFileService;
    private readonly IMediaFileStore _fileStore;
    private char _pathSeparator;
    private string _mediaFieldsFolder;
    private string _usersFolder;
    private readonly MediaOptions _mediaOptions;
    private readonly IUserAssetFolderNameProvider _userAssetFolderNameProvider;

    public ManageMediaFolderAuthorizationHandler(IServiceProvider serviceProvider,
        AttachedMediaFieldFileService attachedMediaFieldFileService,
        IMediaFileStore fileStore,
        IOptions<MediaOptions> options,
        IUserAssetFolderNameProvider userAssetFolderNameProvider)
    {
        _serviceProvider = serviceProvider;
        _attachedMediaFieldFileService = attachedMediaFieldFileService;
        _fileStore = fileStore;
        _mediaOptions = options.Value;
        _userAssetFolderNameProvider = userAssetFolderNameProvider;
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

        if (context.Resource == null)
        {
            return;
        }

        _pathSeparator = _fileStore.Combine("a", "b").Contains('/') ? '/' : '\\';

        // ensure end trailing slash
        _mediaFieldsFolder = _fileStore.NormalizePath(_attachedMediaFieldFileService.MediaFieldsFolder)
                             .TrimEnd(_pathSeparator) + _pathSeparator;

        _usersFolder = _fileStore.NormalizePath(_mediaOptions.AssetsUsersFolder)
                       .TrimEnd(_pathSeparator) + _pathSeparator;

        var path = context.Resource as string;

        var userOwnFolder = _fileStore.NormalizePath(
                            _fileStore.Combine(_usersFolder, _userAssetFolderNameProvider.GetUserAssetFolderName(context.User)))
                            .TrimEnd(_pathSeparator) + _pathSeparator;

        var permission = MediaPermissions.ManageMedia;

        // The users and attached media fields folders are matched ignoring case, as the view handler does: on a
        // case-insensitive file system a path that differs from them only by case is stored in these folders. Requiring
        // the permissions of these folders for such a path is never more permissive than 'ManageMedia', which every one of
        // them implies, even on a case-sensitive store where the path is another folder.
        // The own folder of the user is matched with its exact casing: matching it ignoring case would grant
        // 'ManageOwnMedia' instead of 'ManageOthersMedia' for a folder of another user whose name differs only by case
        // on a case-sensitive store. A case variant of the own folder is therefore authorized as the folder of another user.

        // Handle attached media field folder.
        if (IsAuthorizedFolder(_mediaFieldsFolder, path, StringComparison.OrdinalIgnoreCase) ||
            IsDescendantOfauthorizedFolder(_mediaFieldsFolder, path, StringComparison.OrdinalIgnoreCase))
        {
            permission = MediaPermissions.ManageAttachedMediaFieldsFolder;
        }

        var isOwnFolder = IsAuthorizedFolder(userOwnFolder, path, StringComparison.Ordinal) ||
            IsDescendantOfauthorizedFolder(userOwnFolder, path, StringComparison.Ordinal);

        if (IsAuthorizedFolder(_usersFolder, path, StringComparison.OrdinalIgnoreCase) || isOwnFolder)
        {
            permission = MediaPermissions.ManageOwnMedia;
        }

        if (IsDescendantOfauthorizedFolder(_usersFolder, path, StringComparison.OrdinalIgnoreCase) && !isOwnFolder)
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
        childPath = _fileStore.NormalizePath(childPath)
                    .TrimEnd(_pathSeparator) + _pathSeparator;

        return childPath.Equals(authorizedFolder, comparison);
    }

    private bool IsDescendantOfauthorizedFolder(string authorizedFolder, string childPath, StringComparison comparison)
    {
        childPath = _fileStore.NormalizePath(childPath);
        return childPath.StartsWith(authorizedFolder, comparison);
    }
}
