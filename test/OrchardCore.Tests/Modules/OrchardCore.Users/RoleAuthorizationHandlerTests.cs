using OrchardCore.Security;
using OrchardCore.Security.Permissions;
using OrchardCore.Security.Services;
using OrchardCore.Users;
using OrchardCore.Users.Models;
using OrchardCore.Users.Services;

namespace OrchardCore.Tests.Modules.OrchardCore.Users;

public sealed class RoleAuthorizationHandlerTests
{
    private const string EditorRole = "Editor";

    [Fact]
    public async Task Handle_EditAdministratorWithManagedRole_Fails()
    {
        var succeeded = await HandleAsync(
            UsersPermissions.EditUsers,
            CreateUser(OrchardCoreConstants.Roles.Administrator, EditorRole),
            UsersPermissions.CreateEditUsersInRolePermission(EditorRole));

        Assert.False(succeeded);
    }

    [Fact]
    public async Task Handle_DeleteAdministratorWithManagedRole_Fails()
    {
        var succeeded = await HandleAsync(
            UsersPermissions.DeleteUsers,
            CreateUser(OrchardCoreConstants.Roles.Administrator, EditorRole),
            UsersPermissions.CreateDeleteUsersInRolePermission(EditorRole));

        Assert.False(succeeded);
    }

    [Fact]
    public async Task Handle_ManageAdministratorWithManagedRole_Fails()
    {
        var succeeded = await HandleAsync(
            UsersPermissions.ManageUsers,
            CreateUser(OrchardCoreConstants.Roles.Administrator, EditorRole),
            UsersPermissions.CreatePermissionForManageUsersInRole(EditorRole));

        Assert.False(succeeded);
    }

    [Fact]
    public async Task Handle_EditAdministratorWithAdministratorRolePermission_Succeeds()
    {
        var succeeded = await HandleAsync(
            UsersPermissions.EditUsers,
            CreateUser(OrchardCoreConstants.Roles.Administrator, EditorRole),
            UsersPermissions.CreateEditUsersInRolePermission(OrchardCoreConstants.Roles.Administrator));

        Assert.True(succeeded);
    }

    [Fact]
    public async Task Handle_DeleteAdministratorWithAdministratorRolePermission_Fails()
    {
        var succeeded = await HandleAsync(
            UsersPermissions.DeleteUsers,
            CreateUser(OrchardCoreConstants.Roles.Administrator),
            UsersPermissions.CreateDeleteUsersInRolePermission(OrchardCoreConstants.Roles.Administrator));

        Assert.False(succeeded);
    }

    [Fact]
    public async Task Handle_DeleteAdministratorWithGlobalPermission_Succeeds()
    {
        var succeeded = await HandleAsync(
            UsersPermissions.DeleteUsers,
            CreateUser(OrchardCoreConstants.Roles.Administrator, EditorRole),
            UsersPermissions.DeleteUsers);

        Assert.True(succeeded);
    }

    [Fact]
    public async Task Handle_AssignAdministratorRoleWithAdministratorRolePermission_Fails()
    {
        var succeeded = await HandleAsync(
            UsersPermissions.AssignRoleToUsers,
            new Role { RoleName = OrchardCoreConstants.Roles.Administrator },
            UsersPermissions.CreateAssignRoleToUsersPermission(OrchardCoreConstants.Roles.Administrator));

        Assert.False(succeeded);
    }

    [Fact]
    public async Task Handle_AssignManagedRole_Succeeds()
    {
        var succeeded = await HandleAsync(
            UsersPermissions.AssignRoleToUsers,
            new Role { RoleName = EditorRole },
            UsersPermissions.CreateAssignRoleToUsersPermission(EditorRole));

        Assert.True(succeeded);
    }

    [Fact]
    public async Task Handle_EditUserInManagedRole_Succeeds()
    {
        var succeeded = await HandleAsync(
            UsersPermissions.EditUsers,
            CreateUser(EditorRole),
            UsersPermissions.CreateEditUsersInRolePermission(EditorRole));

        Assert.True(succeeded);
    }

    [Fact]
    public async Task Handle_DeleteUserInManagedRole_Succeeds()
    {
        var succeeded = await HandleAsync(
            UsersPermissions.DeleteUsers,
            CreateUser(EditorRole),
            UsersPermissions.CreateDeleteUsersInRolePermission(EditorRole));

        Assert.True(succeeded);
    }

    private static async Task<bool> HandleAsync(Permission requiredPermission, object resource, params Permission[] grantedPermissions)
    {
        var grantedNames = grantedPermissions.Select(permission => permission.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var authorizationService = new Mock<IAuthorizationService>();
        authorizationService
            .Setup(service => service.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<object>(), It.IsAny<IEnumerable<IAuthorizationRequirement>>()))
            .ReturnsAsync((ClaimsPrincipal user, object resource, IEnumerable<IAuthorizationRequirement> requirements) =>
            {
                return requirements.OfType<PermissionRequirement>().All(requirement => grantedNames.Contains(requirement.Permission.Name))
                    ? AuthorizationResult.Success()
                    : AuthorizationResult.Failed();
            });

        var roleService = new Mock<IRoleService>();
        roleService
            .Setup(service => service.GetRolesAsync())
            .ReturnsAsync(
            [
                new Role { RoleName = OrchardCoreConstants.Roles.Administrator },
                new Role { RoleName = EditorRole },
            ]);
        roleService
            .Setup(service => service.IsAdminRoleAsync(It.IsAny<string>()))
            .Returns((string role) => ValueTask.FromResult(string.Equals(role, OrchardCoreConstants.Roles.Administrator, StringComparison.OrdinalIgnoreCase)));
        roleService
            .Setup(service => service.IsSystemRoleAsync(It.IsAny<string>()))
            .Returns((string role) => ValueTask.FromResult(string.Equals(role, OrchardCoreConstants.Roles.Administrator, StringComparison.OrdinalIgnoreCase)));

        var services = new ServiceCollection()
            .AddSingleton(authorizationService.Object)
            .AddSingleton(roleService.Object)
            .BuildServiceProvider();

        var handler = new RoleAuthorizationHandler(services);

        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "manager")], "Test"));
        var context = new AuthorizationHandlerContext([new PermissionRequirement(requiredPermission)], principal, resource);

        await handler.HandleAsync(context);

        return context.HasSucceeded;
    }

    private static User CreateUser(params string[] roleNames)
    {
        return new User
        {
            UserId = "target",
            UserName = "target",
            RoleNames = [.. roleNames],
        };
    }
}
