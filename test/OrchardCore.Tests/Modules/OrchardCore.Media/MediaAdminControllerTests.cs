using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OrchardCore.Media;
using OrchardCore.Media.Controllers;
using OrchardCore.Security;

namespace OrchardCore.Tests.Modules.OrchardCore.Media;

public class MediaAdminControllerTests
{
    [Fact]
    public async Task MoveMediaList_TargetPathOutsideAuthorizedFolders_DoesNotMoveFile()
    {
        // A user only authorized for their own folder tries to move another user's file into
        // their own folder by supplying a multi-segment "mediaNames" entry that resolves outside
        // both authorized folders. The check on the resolved source/target paths must catch this
        // even though the caller-declared folders ("root" / attacker's own folder) both pass.
        var authorizationService = CreateAuthorizationService(string.Empty, "_users/attacker");
        var mediaFileStore = new Mock<IMediaFileStore>();
        var controller = CreateController(authorizationService, mediaFileStore);

        var result = await controller.MoveMediaList(["_users/victim/photo.jpg"], "root", "_users/attacker");

        Assert.IsType<BadRequestObjectResult>(result);
        mediaFileStore.Verify(
            store => store.MoveFileAsync(It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task MoveMediaList_TraversalSegmentInName_DoesNotMoveFile()
    {
        var authorizationService = CreateAuthorizationService("_users/attacker", "_users/attacker/deep");
        var mediaFileStore = new Mock<IMediaFileStore>();
        var controller = CreateController(authorizationService, mediaFileStore);

        var result = await controller.MoveMediaList(["../victim/secret.pdf"], "_users/attacker", "_users/attacker/deep");

        Assert.IsType<BadRequestObjectResult>(result);
        mediaFileStore.Verify(
            store => store.MoveFileAsync(It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task MoveMediaList_SourceAndTargetWithinAuthorizedFolders_MovesFile()
    {
        var authorizationService = CreateAuthorizationService("_users/owner", "_users/owner/sub");
        var mediaFileStore = new Mock<IMediaFileStore>();
        mediaFileStore.Setup(store => store.MoveFileAsync("_users/owner/photo.jpg", "_users/owner/sub/photo.jpg"))
            .Returns(Task.CompletedTask);
        var controller = CreateController(authorizationService, mediaFileStore);

        var result = await controller.MoveMediaList(["photo.jpg"], "_users/owner", "_users/owner/sub");

        Assert.IsType<OkResult>(result);
        mediaFileStore.Verify(
            store => store.MoveFileAsync("_users/owner/photo.jpg", "_users/owner/sub/photo.jpg"),
            Times.Once);
    }

    [Fact]
    public async Task DeleteMediaList_PathOutsideAuthorizedFolders_IsForbidden()
    {
        // The user can manage attached media field folders anywhere, but only their own media folder:
        // deleting another user's file must be checked against the media folder permission.
        var authorizationService = CreateAuthorizationService("_Users/attacker");
        var mediaFileStore = new Mock<IMediaFileStore>();
        var controller = CreateController(authorizationService, mediaFileStore);

        var result = await controller.DeleteMediaList(["_Users/attacker/own.jpg", "_Users/other/x.jpg"]);

        Assert.IsType<ForbidResult>(result);
        mediaFileStore.Verify(store => store.TryDeleteFileAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task DeleteMediaList_PathsWithinAuthorizedFolders_DeletesFiles()
    {
        var authorizationService = CreateAuthorizationService("_Users/owner");
        var mediaFileStore = new Mock<IMediaFileStore>();
        mediaFileStore.Setup(store => store.TryDeleteFileAsync(It.IsAny<string>()))
            .ReturnsAsync(true);
        var controller = CreateController(authorizationService, mediaFileStore);

        var result = await controller.DeleteMediaList(["_Users/owner/a.jpg", "_Users/owner/sub/b.jpg"]);

        Assert.IsType<OkResult>(result);
        mediaFileStore.Verify(store => store.TryDeleteFileAsync("_Users/owner/a.jpg"), Times.Once);
        mediaFileStore.Verify(store => store.TryDeleteFileAsync("_Users/owner/sub/b.jpg"), Times.Once);
    }

    private static AdminController CreateController(IAuthorizationService authorizationService, Mock<IMediaFileStore> mediaFileStore)
    {
        var localizer = new Mock<IStringLocalizer<AdminController>>();
        localizer.Setup(l => l[It.IsAny<string>()])
            .Returns((string key) => new LocalizedString(key, key));
        localizer.Setup(l => l[It.IsAny<string>(), It.IsAny<object[]>()])
            .Returns((string key, object[] args) => new LocalizedString(key, string.Format(CultureInfo.InvariantCulture, key, args)));

        var controller = new AdminController(
            mediaFileStore.Object,
            mediaNameNormalizerService: null,
            authorizationService,
            contentTypeProvider: null,
            Options.Create(new MediaOptions()),
            NullLogger<AdminController>.Instance,
            localizer.Object,
            userAssetFolderNameProvider: null,
            chunkFileUploadService: null,
            fileVersionProvider: null,
            serviceProvider: null,
            attachedMediaFieldFileService: null)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity("Test")),
                },
            },
        };

        return controller;
    }

    private static IAuthorizationService CreateAuthorizationService(params string[] authorizedFolders)
    {
        var authorized = authorizedFolders.ToHashSet(StringComparer.Ordinal);
        var authorizationService = new Mock<IAuthorizationService>();

        authorizationService
            .Setup(service => service.AuthorizeAsync(
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<object>(),
                It.IsAny<IEnumerable<IAuthorizationRequirement>>()))
            .Returns<ClaimsPrincipal, object, IEnumerable<IAuthorizationRequirement>>((_, resource, requirements) =>
            {
                var permissionRequirement = requirements.OfType<PermissionRequirement>().FirstOrDefault();

                if (permissionRequirement is null)
                {
                    return Task.FromResult(AuthorizationResult.Failed());
                }

                // Every user of these tests can manage media and attached media field folders anywhere,
                // only their access to media folders is restricted.
                if (permissionRequirement.Permission.Name == MediaPermissions.ManageMedia.Name
                    || permissionRequirement.Permission.Name == MediaPermissions.ManageAttachedMediaFieldsFolder.Name)
                {
                    return Task.FromResult(AuthorizationResult.Success());
                }

                if (permissionRequirement.Permission.Name == MediaPermissions.ManageMediaFolder.Name
                    && resource is string rawPath
                    && authorized.Any(folder =>
                    {
                        // Mirror ManageMediaFolderAuthorizationHandler's real behavior: it resolves
                        // ".." segments against the file store before comparing, so the mock must
                        // do the same instead of a naive string-prefix check (which a raw ".."
                        // segment would otherwise slip past).
                        var path = CollapseDotSegments(rawPath);

                        return string.Equals(path, folder, StringComparison.Ordinal)
                            || path.StartsWith(folder + "/", StringComparison.Ordinal)
                            || (folder.Length == 0 && !path.Contains('/'));
                    }))
                {
                    return Task.FromResult(AuthorizationResult.Success());
                }

                return Task.FromResult(AuthorizationResult.Failed());
            });

        return authorizationService.Object;
    }

    private static string CollapseDotSegments(string path)
    {
        var segments = new List<string>();

        foreach (var segment in path.Split('/'))
        {
            if (segment is "" or ".")
            {
                continue;
            }

            if (segment == "..")
            {
                if (segments.Count > 0)
                {
                    segments.RemoveAt(segments.Count - 1);
                }

                continue;
            }

            segments.Add(segment);
        }

        return string.Join('/', segments);
    }
}
