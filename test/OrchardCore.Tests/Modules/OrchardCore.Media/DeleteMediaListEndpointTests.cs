using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using OrchardCore.Media;
using OrchardCore.Media.Endpoints.Api;
using OrchardCore.Security;

namespace OrchardCore.Tests.Modules.OrchardCore.Media;

public class DeleteMediaListEndpointTests
{
    private static readonly MethodInfo s_handleAsyncMethod = typeof(DeleteMediaListEndpoint)
        .GetMethod("HandleAsync", BindingFlags.NonPublic | BindingFlags.Static);

    [Fact]
    public async Task HandleAsync_PathOutsideAuthorizedFolders_IsForbidden()
    {
        // The user can manage attached media field folders anywhere, but only their own media folder:
        // deleting another user's file must be checked against the media folder permission.
        var authorizationService = CreateAuthorizationService("_Users/attacker");
        var mediaFileStore = new Mock<IMediaFileStore>();

        var result = await InvokeAsync(authorizationService, mediaFileStore, ["_Users/attacker/own.jpg", "_Users/other/x.jpg"]);

        var problem = Assert.IsType<ProblemHttpResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, problem.StatusCode);
        mediaFileStore.Verify(store => store.TryDeleteFileAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_PathsWithinAuthorizedFolders_DeletesFiles()
    {
        var authorizationService = CreateAuthorizationService("_Users/owner");
        var mediaFileStore = new Mock<IMediaFileStore>();
        mediaFileStore.Setup(store => store.TryDeleteFileAsync(It.IsAny<string>()))
            .ReturnsAsync(true);

        var result = await InvokeAsync(authorizationService, mediaFileStore, ["_Users/owner/a.jpg", "_Users/owner/sub/b.jpg"]);

        Assert.IsType<Ok>(result);
        mediaFileStore.Verify(store => store.TryDeleteFileAsync("_Users/owner/a.jpg"), Times.Once);
        mediaFileStore.Verify(store => store.TryDeleteFileAsync("_Users/owner/sub/b.jpg"), Times.Once);
    }

    private static async Task<IResult> InvokeAsync(
        IAuthorizationService authorizationService,
        Mock<IMediaFileStore> mediaFileStore,
        List<string> paths)
    {
        var services = new ServiceCollection();

        var problemLocalizer = new Mock<IStringLocalizer<ProblemDetailsApiLocalization>>();
        problemLocalizer.Setup(l => l[It.IsAny<string>()])
            .Returns((string key) => new LocalizedString(key, key));
        services.AddSingleton(problemLocalizer.Object);

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity("Test")),
            RequestServices = services.BuildServiceProvider(),
        };

        var task = (Task<IResult>)s_handleAsyncMethod.Invoke(
            null,
            [httpContext, authorizationService, mediaFileStore.Object, paths]);

        return await task;
    }

    private static IAuthorizationService CreateAuthorizationService(string authorizedFolder)
    {
        var authorizationService = new Mock<IAuthorizationService>();

        authorizationService
            .Setup(service => service.AuthorizeAsync(
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<object>(),
                It.IsAny<IEnumerable<IAuthorizationRequirement>>()))
            .Returns<ClaimsPrincipal, object, IEnumerable<IAuthorizationRequirement>>((_, resource, requirements) =>
            {
                var permissionName = requirements.OfType<PermissionRequirement>().FirstOrDefault()?.Permission.Name;

                // The user can manage media and attached media field folders anywhere, only their access
                // to media folders is restricted.
                var isAuthorized = permissionName == MediaPermissions.ManageMedia.Name
                    || permissionName == MediaPermissions.ManageAttachedMediaFieldsFolder.Name
                    || (permissionName == MediaPermissions.ManageMediaFolder.Name
                        && resource is string path
                        && path.StartsWith(authorizedFolder + "/", StringComparison.Ordinal));

                return Task.FromResult(isAuthorized ? AuthorizationResult.Success() : AuthorizationResult.Failed());
            });

        return authorizationService.Object;
    }
}
