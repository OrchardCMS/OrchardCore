using OrchardCore.Extensions;
using OrchardCore.Json;
using OrchardCore.Security;
using OrchardCore.Security.Permissions;
using OrchardCore.Security.Services;
using OrchardCore.Tests.Utilities;
using OrchardCore.Users;
using OrchardCore.Users.Indexes;
using OrchardCore.Users.Models;
using OrchardCore.Users.Services;
using YesSql.Filters.Query;
using YesSql.Provider.Sqlite;
using YesSql.Serialization;
using YesSql.Sql;

namespace OrchardCore.Tests.Modules.OrchardCore.Users;

public sealed class RolesAdminListFilterProviderTests : IAsyncLifetime
{
    private IStore _store;
    private string _databasePath;

    public async ValueTask InitializeAsync()
    {
        _databasePath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        _store = await StoreFactory.CreateAndInitializeAsync(
            new Configuration().UseSqLite($"Data Source={_databasePath};Pooling=False"));

        var jsonOptions = new DocumentJsonSerializerOptions();
        new DocumentJsonSerializerOptionsConfiguration(Options.Create(new JsonDerivedTypesOptions())).Configure(jsonOptions);
        _store.Configuration.ContentSerializer = new DefaultContentJsonSerializer(Options.Create(jsonOptions));

        await using (var session = _store.CreateSession())
        {
            var builder = new SchemaBuilder(_store.Configuration, await session.BeginTransactionAsync());

            await builder.CreateMapIndexTableAsync<UserIndex>(table => table
                .Column<string>("NormalizedUserName")
                .Column<string>("NormalizedEmail")
                .Column<bool>("IsEnabled", column => column.NotNull().WithDefault(true))
                .Column<bool>("IsLockoutEnabled", column => column.NotNull().WithDefault(false))
                .Column<DateTime?>("LockoutEndUtc", column => column.Nullable())
                .Column<int>("AccessFailedCount", column => column.NotNull().WithDefault(0))
                .Column<string>("UserId"));

            await builder.CreateReduceIndexTableAsync<UserByRoleNameIndex>(table => table
                .Column<string>("RoleName")
                .Column<int>("Count"));

            await session.SaveChangesAsync();
        }

        _store.RegisterIndexes([new UserIndexProvider(), new UserByRoleNameIndexProvider(new UpperInvariantLookupNormalizer())]);

        await using (var session = _store.CreateSession())
        {
            await session.SaveAsync(CreateUser("editor", "Editor"));
            await session.SaveAsync(CreateUser("author", "Author"));
            await session.SaveAsync(CreateUser("admin", OrchardCoreConstants.Roles.Administrator));
            await session.SaveChangesAsync();
        }
    }

    public ValueTask DisposeAsync()
    {
        _store?.Dispose();
        TestFileHelper.TryDelete(_databasePath);

        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task Query_ListUsersInOneRole_ReturnsOnlyUsersInThatRole()
    {
        var userNames = await QueryUserNamesAsync(UsersPermissions.CreateListUsersInRolePermission("Editor"));

        Assert.Equal(["editor"], userNames);
    }

    [Fact]
    public async Task Query_ListUsersInTwoRoles_ReturnsUsersInBothRoles()
    {
        var userNames = await QueryUserNamesAsync(
            UsersPermissions.CreateListUsersInRolePermission("Editor"),
            UsersPermissions.CreateListUsersInRolePermission("Author"));

        Assert.Equal(["author", "editor"], userNames);
    }

    [Fact]
    public async Task Query_NoListUsersInRolePermission_ReturnsNoUsers()
    {
        var userNames = await QueryUserNamesAsync(UsersPermissions.CreateEditUsersInRolePermission("Editor"));

        Assert.Empty(userNames);
    }

    [Fact]
    public async Task Query_ListUsersPermission_ReturnsAllUsers()
    {
        var userNames = await QueryUserNamesAsync(UsersPermissions.ListUsers);

        Assert.Equal(["admin", "author", "editor"], userNames);
    }

    private async Task<string[]> QueryUserNamesAsync(params Permission[] grantedPermissions)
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
                new Role { RoleName = "Editor" },
                new Role { RoleName = "Author" },
                new Role { RoleName = OrchardCoreConstants.Roles.Authenticated },
            ]);
        roleService
            .Setup(service => service.IsAdminRoleAsync(It.IsAny<string>()))
            .Returns((string role) => ValueTask.FromResult(role == OrchardCoreConstants.Roles.Administrator));
        roleService
            .Setup(service => service.IsSystemRoleAsync(It.IsAny<string>()))
            .Returns((string role) => ValueTask.FromResult(role is OrchardCoreConstants.Roles.Administrator or OrchardCoreConstants.Roles.Authenticated));

        var httpContextAccessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "manager")], "Test")),
            },
        };

        var services = new ServiceCollection()
            .AddSingleton<IHttpContextAccessor>(httpContextAccessor)
            .AddSingleton(authorizationService.Object)
            .AddSingleton(roleService.Object)
            .AddSingleton<ILookupNormalizer, UpperInvariantLookupNormalizer>()
            .BuildServiceProvider();

        var builder = new QueryEngineBuilder<User>();
        new RolesAdminListFilterProvider().Build(builder);
        var filterResult = builder.Build().Parse(string.Empty);

        await using var session = _store.CreateSession();
        var query = await filterResult.ExecuteAsync(new UserQueryContext(services, session.Query<User>()));

        return (await query.ListAsync(TestContext.Current.CancellationToken))
            .Select(user => user.UserName)
            .Order(StringComparer.Ordinal)
            .ToArray();
    }

    private static User CreateUser(string userName, params string[] roleNames)
    {
        return new User
        {
            UserId = userName,
            UserName = userName,
            NormalizedUserName = userName.ToUpperInvariant(),
            RoleNames = [.. roleNames],
        };
    }
}
