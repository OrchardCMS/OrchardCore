using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.Media;
using OrchardCore.Media.Services;
using OrchardCore.Security;
using OrchardCore.Security.AuthorizationHandlers;
using OrchardCore.Security.Permissions;
using OrchardCore.Tests.Security;

namespace OrchardCore.Tests.Modules.OrchardCore.Media.SecureMedia;

public class ManageMediaFolderAuthorizationHandlerTests
{
    private const string UsersFolder = "_users";

    [Theory]
    [InlineData("_Users/other-user-folder/new-file.svg")]
    [InlineData("_USERS/other-user-folder/new-file.svg")]
    [InlineData("_Users/new-folder")]
    [InlineData("mediafields/temp/other-user-folder/new-file.svg")]
    [InlineData("MediaFields/temp/other-user-folder/new-file.svg")]
    [InlineData("MEDIAFIELDS/temp/user-folder/new-file.svg")]
    public async Task Authorize_OwnMediaPermissionAndProtectedFolderInAnyCase_Fails(string resource)
        => await AssertAuthorizationAsync(MediaPermissions.ManageOwnMedia, resource, shouldSucceed: false);

    [Theory]
    [InlineData("_users/user-folder/new-file.svg")]
    [InlineData("_users")]
    [InlineData("_Users")]
    [InlineData("new-folder/new-file.svg")]
    public async Task Authorize_OwnMediaPermissionAndOwnFolderOrUnprotectedFolder_Succeeds(string resource)
        => await AssertAuthorizationAsync(MediaPermissions.ManageOwnMedia, resource, shouldSucceed: true);

    [Theory]
    [InlineData("_Users/user-folder/new-file.svg")]
    [InlineData("_users/User-Folder/new-file.svg")]
    public async Task Authorize_OwnMediaPermissionAndCaseVariantOfOwnFolder_Fails(string resource)
        => await AssertAuthorizationAsync(MediaPermissions.ManageOwnMedia, resource, shouldSucceed: false);

    [Theory]
    [InlineData("_Users/other-user-folder/new-file.svg")]
    [InlineData("_Users/user-folder/new-file.svg")]
    public async Task Authorize_OthersMediaPermissionAndCaseVariantOfUsersFolder_Succeeds(string resource)
        => await AssertAuthorizationAsync(MediaPermissions.ManageOthersMedia, resource, shouldSucceed: true);

    [Theory]
    [InlineData("mediafields/temp/user-folder/new-file.svg")]
    [InlineData("MediaFields/temp/user-folder/new-file.svg")]
    public async Task Authorize_AttachedMediaFieldsPermissionAndCaseVariantOfMediaFieldsFolder_Succeeds(string resource)
        => await AssertAuthorizationAsync(MediaPermissions.ManageAttachedMediaFieldsFolder, resource, shouldSucceed: true);

    private static async Task AssertAuthorizationAsync(Permission grantedPermission, string resource, bool shouldSucceed)
    {
        // Arrange
        var handler = CreateHandler();
        var context = PermissionHandlerHelper.CreateTestAuthorizationHandlerContext(
            MediaPermissions.ManageMediaFolder,
            [grantedPermission.Name],
            authenticated: true,
            resource);

        // Act
        await handler.HandleAsync(context);

        // Assert
        Assert.Equal(shouldSucceed, context.HasSucceeded);
    }

    private static ManageMediaFolderAuthorizationHandler CreateHandler()
    {
        var defaultHttpContext = new DefaultHttpContext();
        var httpContextAccessor = Mock.Of<IHttpContextAccessor>(hca => hca.HttpContext == defaultHttpContext);

        var mockMediaFileStore = new Mock<IMediaFileStore>();

        var mockMediaOptions = new Mock<IOptions<MediaOptions>>();
        mockMediaOptions.Setup(o => o.Value).Returns(new MediaOptions
        {
            AssetsUsersFolder = UsersFolder,
            AllowedFileExtensions = [".png", ".svg"],
        });

        var mockUserAssetFolderNameProvider = new Mock<IUserAssetFolderNameProvider>();
        mockUserAssetFolderNameProvider
            .Setup(afp => afp.GetUserAssetFolderName(It.Is<ClaimsPrincipal>(cp => cp.Identity.AuthenticationType == "Test")))
            .Returns("user-folder");

        var attachedMediaFieldFileService = new AttachedMediaFieldFileService(
            mockMediaFileStore.Object,
            httpContextAccessor,
            mockUserAssetFolderNameProvider.Object);

        // Create an IAuthorizationService mock that mimics how OC is granting permissions.
        var mockAuthorizationService = new Mock<IAuthorizationService>();
        mockAuthorizationService
            .Setup(authorizeService => authorizeService.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<object>(), It.IsAny<IEnumerable<IAuthorizationRequirement>>()))
            .Returns<ClaimsPrincipal, object, IEnumerable<IAuthorizationRequirement>>(async (user, resource, requirements) =>
            {
                var context = new AuthorizationHandlerContext(requirements, user, resource);
                var permissionGrantingService = new DefaultPermissionGrantingService();
                var handler = new PermissionHandler(permissionGrantingService);

                await handler.HandleAsync(context);

                return new DefaultAuthorizationEvaluator().Evaluate(context);
            });

        var services = new ServiceCollection();
        services.AddTransient(sp => mockAuthorizationService.Object);
        var serviceProvider = services.BuildServiceProvider();

        return new ManageMediaFolderAuthorizationHandler(
            serviceProvider,
            attachedMediaFieldFileService,
            mockMediaFileStore.Object,
            mockMediaOptions.Object,
            mockUserAssetFolderNameProvider.Object);
    }
}
