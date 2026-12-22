using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using OrchardCore.Admin;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Layout;
using OrchardCore.Modules;
using OrchardCore.Secrets.ViewModels;

namespace OrchardCore.Secrets.Filters;

/// <summary>
/// Warns the users who can view secrets about expired and expiring secrets on the admin dashboard, whatever their
/// roles. The Secrets list renders the same warning itself.
/// </summary>
public sealed class SecretExpirationWarningFilter : IAsyncResultFilter
{
    private readonly ISecretManager _secretManager;
    private readonly IAuthorizationService _authorizationService;
    private readonly IClock _clock;
    private readonly ILayoutAccessor _layoutAccessor;

    public SecretExpirationWarningFilter(
        ISecretManager secretManager,
        IAuthorizationService authorizationService,
        IClock clock,
        ILayoutAccessor layoutAccessor)
    {
        _secretManager = secretManager;
        _authorizationService = authorizationService;
        _clock = clock;
        _layoutAccessor = layoutAccessor;
    }

    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        if (context.IsViewOrPageResult() &&
            AdminAttribute.IsApplied(context.HttpContext) &&
            IsDashboard(context) &&
            context.HttpContext.User.Identity?.IsAuthenticated == true &&
            // ManageSecrets implies ViewSecrets.
            await _authorizationService.AuthorizeAsync(context.HttpContext.User, SecretsPermissions.ViewSecrets))
        {
            var now = _clock.UtcNow;
            var warningThreshold = now.AddDays(30);
            var expiredCount = 0;
            var expiringCount = 0;

            foreach (var secret in await _secretManager.GetSecretInfosAsync())
            {
                if (secret.ExpiresUtc is not DateTime expiration)
                {
                    continue;
                }

                if (expiration < now)
                {
                    expiredCount++;
                }
                else if (expiration < warningThreshold)
                {
                    expiringCount++;
                }
            }

            if (expiredCount > 0 || expiringCount > 0)
            {
                _layoutAccessor.Layout.GetOrAddZone("Messages").Add(new Shape("SecretsExpirationWarning", new SecretsExpirationWarningViewModel
                {
                    ExpiredCount = expiredCount,
                    ExpiringCount = expiringCount,
                    ShowReviewLink = true,
                }));
            }
        }

        await next();
    }

    // The admin root is served by the Admin module, or by the Admin Dashboard module when it is enabled.
    private static bool IsDashboard(ResultExecutingContext context)
    {
        var values = context.RouteData.Values;

        return IsRoute(values, "OrchardCore.Admin", "Admin", "Index") ||
            IsRoute(values, "OrchardCore.AdminDashboard", "Dashboard", "Index");
    }

    private static bool IsRoute(RouteValueDictionary values, string area, string controller, string action)
        => string.Equals(values["area"] as string, area, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(values["controller"] as string, controller, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(values["action"] as string, action, StringComparison.OrdinalIgnoreCase);
}
