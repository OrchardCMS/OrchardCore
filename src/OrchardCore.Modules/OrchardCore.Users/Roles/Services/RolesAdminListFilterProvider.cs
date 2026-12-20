using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Security.Services;
using OrchardCore.Users.Indexes;
using OrchardCore.Users.Models;
using YesSql.Filters.Query;
using YesSql.Services;

namespace OrchardCore.Users.Services;

public sealed class RolesAdminListFilterProvider : IUsersAdminListFilterProvider
{
    public void Build(QueryEngineBuilder<User> builder)
    {
        builder.WithNamedTerm("role-restriction", builder => builder
            .OneCondition(async (contentType, query, ctx) =>
            {
                var context = (UserQueryContext)ctx;

                var httpContextAccessor = context.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
                var authorizationService = context.ServiceProvider.GetRequiredService<IAuthorizationService>();
                var roleService = context.ServiceProvider.GetRequiredService<IRoleService>();

                var user = httpContextAccessor.HttpContext?.User;

                if (user != null && !await authorizationService.AuthorizeAsync(user, UsersPermissions.ListUsers))
                {
                    // At this point the user cannot see all users, so only list the users of the roles
                    // for which the user has been granted the permission to list users.
                    var keyNormalizer = context.ServiceProvider.GetRequiredService<ILookupNormalizer>();
                    var accessibleRoles = new List<string>();

                    foreach (var role in await roleService.GetAssignableRolesAsync())
                    {
                        if (await authorizationService.AuthorizeAsync(user, UsersPermissions.CreateListUsersInRolePermission(role.RoleName)))
                        {
                            accessibleRoles.Add(keyNormalizer.NormalizeName(role.RoleName));
                        }
                    }

                    if (accessibleRoles.Count == 0)
                    {
                        // The user cannot list the users of any role, the identifiers of the documents are always
                        // positive, so this condition returns no users.
                        query.With<UserIndex>(index => index.Id < 0);
                    }
                    else
                    {
                        query.With<UserByRoleNameIndex>(index => index.RoleName.IsIn(accessibleRoles));
                    }
                }

                return query;
            }).AlwaysRun()
        );
    }
}
