using OrchardCore.Tests.Apis.Context;
using OrchardCore.Users;
using OrchardCore.Users.Models;
using OrchardCore.Users.Services;

namespace OrchardCore.Tests.Modules.OrchardCore.Users;

public class UserServiceTests
{
    [Fact]
    public async Task GetUsersWithoutRolesAsync_ExplicitAuthenticatedRole_ExcludesUser()
    {
        var userWithoutRoles = new User { UserId = "u1", UserName = "noroles" };
        var userWithExplicitAuthenticatedRole = new User
        {
            UserId = "u2",
            UserName = "explicitauth",
            RoleNames = [OrchardCoreConstants.Roles.Authenticated],
        };

        var userManager = UsersMockHelper.MockUserManager<IUser>();
        userManager
            .Setup(m => m.GetUsersInRoleAsync(OrchardCoreConstants.Roles.Authenticated))
            .ReturnsAsync([userWithoutRoles, userWithExplicitAuthenticatedRole]);
        userManager
            .Setup(m => m.GetRolesAsync(userWithoutRoles))
            .ReturnsAsync([]);
        userManager
            .Setup(m => m.GetRolesAsync(userWithExplicitAuthenticatedRole))
            .ReturnsAsync([OrchardCoreConstants.Roles.Authenticated]);

        var userService = CreateUserService(userManager.Object);

        var result = await userService.GetUsersWithoutRolesAsync();

        var onlyUser = Assert.Single(result);
        Assert.Same(userWithoutRoles, onlyUser);
        userManager.Verify(m => m.GetUsersInRoleAsync(OrchardCoreConstants.Roles.Authenticated), Times.Once);
        userManager.Verify(m => m.GetRolesAsync(userWithoutRoles), Times.Once);
        userManager.Verify(m => m.GetRolesAsync(userWithExplicitAuthenticatedRole), Times.Once);
    }

    [Fact]
    public async Task GetUsersWithoutRolesAsync_NoMatchingUsers_ReturnsEmpty()
    {
        var userManager = UsersMockHelper.MockUserManager<IUser>();
        userManager
            .Setup(m => m.GetUsersInRoleAsync(OrchardCoreConstants.Roles.Authenticated))
            .ReturnsAsync([]);

        var userService = CreateUserService(userManager.Object);

        var result = await userService.GetUsersWithoutRolesAsync();

        Assert.Empty(result);
        userManager.Verify(m => m.GetRolesAsync(It.IsAny<IUser>()), Times.Never);
    }

    [Fact]
    public async Task GetUsersWithoutRolesAsync_WithSiteContext_ReturnsOnlyUsersWithoutRoles()
    {
        using var context = new SiteContext();
        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IUser>>();

            var userWithoutRole = new User
            {
                UserName = "noroleuser",
                Email = "norole@orchardcore.test",
                EmailConfirmed = true,
                IsEnabled = true,
            };

            var userWithRole = new User
            {
                UserName = "adminroleuser",
                Email = "adminrole@orchardcore.test",
                EmailConfirmed = true,
                IsEnabled = true,
            };

            Assert.True((await userManager.CreateAsync(userWithoutRole, "TestPassword1!")).Succeeded);
            Assert.True((await userManager.CreateAsync(userWithRole, "TestPassword1!")).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(userWithRole, OrchardCoreConstants.Roles.Administrator)).Succeeded);
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var userService = scope.ServiceProvider.GetRequiredService<IUserService>();

            var usersWithoutRoles = await userService.GetUsersWithoutRolesAsync();

            Assert.Contains(usersWithoutRoles, u => u.UserName == "noroleuser");
            Assert.DoesNotContain(usersWithoutRoles, u => u.UserName == "adminroleuser");
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IUser>>();
            var userWithRole = await userManager.FindByNameAsync("adminroleuser");

            Assert.NotNull(userWithRole);
            Assert.True((await userManager.RemoveFromRoleAsync(userWithRole, OrchardCoreConstants.Roles.Administrator)).Succeeded);
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var userService = scope.ServiceProvider.GetRequiredService<IUserService>();

            var usersWithoutRoles = await userService.GetUsersWithoutRolesAsync();

            Assert.Contains(usersWithoutRoles, u => u.UserName == "noroleuser");
            Assert.Contains(usersWithoutRoles, u => u.UserName == "adminroleuser");
        });
    }

    private static UserService CreateUserService(UserManager<IUser> userManager)
        => new(
            signInManager: null,
            userManager,
            Options.Create(new IdentityOptions()),
            passwordRecoveryFormEvents: [],
            registrationFormEvents: [],
            registrationOptions: null,
            siteService: null,
            handlers: [],
            timingNormalization: null,
            NullLogger<UserService>.Instance,
            Mock.Of<IStringLocalizer<UserService>>());
}
