using OrchardCore.ContentManagement;
using OrchardCore.Contents.Security;
using OrchardCore.Security;
using OrchardCore.Security.Permissions;

namespace OrchardCore.Tests.Apis.Context;

internal sealed class PermissionContextAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly PermissionsContext _permissionsContext;

    // Used for http based graphql tests, marries a permission context to a request
    public PermissionContextAuthorizationHandler(IHttpContextAccessor httpContextAccessor, IDictionary<string, PermissionsContext> permissionsContexts)
    {
        _permissionsContext = new PermissionsContext();

        if (httpContextAccessor.HttpContext == null)
        {
            return;
        }

        var requestContext = httpContextAccessor.HttpContext.Request;

        if (requestContext?.Headers.ContainsKey("PermissionsContext") == true &&
            permissionsContexts.TryGetValue(requestContext.Headers["PermissionsContext"], out var permissionsContext))
        {
            _permissionsContext = permissionsContext;
        }
    }

    // Used for static graphql test; passes a permissionsContext directly
    public PermissionContextAuthorizationHandler(PermissionsContext permissionsContext)
    {
        _permissionsContext = permissionsContext;
    }

    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        var permissions = (_permissionsContext.AuthorizedPermissions ?? []).ToList();

        if (!_permissionsContext.UsePermissionsContext)
        {
            context.Succeed(requirement);
        }
        else if (permissions.Contains(requirement.Permission))
        {
            context.Succeed(requirement);
        }
        else
        {
            var grantingNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            GetGrantingNamesInternal(requirement.Permission, grantingNames);

            // A permission evaluated on a content item is also granted by the permission of its content type,
            // as 'ContentTypeAuthorizationHandler' does, which this handler would otherwise always revoke.
            var contentType = context.Resource switch
            {
                ContentItem contentItem => contentItem.ContentType,
                string name => name,
                _ => null,
            };

            if (!string.IsNullOrEmpty(contentType) &&
                ContentTypePermissionsHelper.ConvertToDynamicPermission(requirement.Permission) is { } template)
            {
                GetGrantingNamesInternal(ContentTypePermissionsHelper.CreateDynamicPermission(template, contentType), grantingNames);
            }

            if (permissions.Any(p => grantingNames.Contains(p.Name)))
            {
                context.Succeed(requirement);
            }
            else
            {
                context.Fail();
            }
        }

        return Task.CompletedTask;
    }

    private static void GetGrantingNamesInternal(Permission permission, HashSet<string> stack)
    {
        // The given name is tested
        stack.Add(permission.Name);

        // Iterate implied permissions to grant, it present
        if (permission.ImpliedBy != null && permission.ImpliedBy.Any())
        {
            foreach (var impliedBy in permission.ImpliedBy)
            {
                // Avoid potential recursion
                if (impliedBy == null || stack.Contains(impliedBy.Name))
                {
                    continue;
                }

                // Otherwise accumulate the implied permission names recursively
                GetGrantingNamesInternal(impliedBy, stack);
            }
        }
    }
}

public class PermissionsContext
{
    public IEnumerable<Permission> AuthorizedPermissions { get; set; } = [];

    public bool UsePermissionsContext { get; set; }
}

internal sealed class StubIdentity : IIdentity
{
    public string AuthenticationType => "TEST TEST";

    public bool IsAuthenticated => true;

    public string Name => "Mr Robot";
}
