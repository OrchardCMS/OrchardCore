using Microsoft.AspNetCore.Mvc.Filters;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Layout;
using OrchardCore.Navigation;

namespace OrchardCore.Admin;

/// <summary>
/// This filter inject a Navigation shape in the Navigation zone of the Layout
/// for any ViewResult returned from an Admin controller.
/// </summary>
public sealed class AdminMenuFilter : IAsyncResultFilter
{
    private readonly ILayoutAccessor _layoutAccessor;

    public AdminMenuFilter(ILayoutAccessor layoutAccessor)
    {
        _layoutAccessor = layoutAccessor;
    }

    public async Task OnResultExecutionAsync(ResultExecutingContext filterContext, ResultExecutionDelegate next)
    {
        // Should only run on a full view rendering result
        if (!filterContext.IsViewOrPageResult())
        {
            await next();
            return;
        }

        // Should only run on the Admin
        if (!AdminAttribute.IsApplied(filterContext.HttpContext))
        {
            await next();
            return;
        }

        // Should only run for authenticated users
        if (!(filterContext.HttpContext.User?.Identity?.IsAuthenticated ?? false))
        {
            await next();
            return;
        }

        // Don't create the menu if the status code is 3xx
        var statusCode = filterContext.HttpContext.Response.StatusCode;
        if (statusCode >= 300 && statusCode < 400)
        {
            await next();
            return;
        }

        // Populate main nav
        _layoutAccessor.Layout.GetOrAddZone("Navigation")
            .Add(new Shape("Navigation", new NavigationViewModel { MenuName = NavigationConstants.AdminId }));

        await next();
    }
}
