using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Filters;
using OrchardCore.Admin;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Layout;

namespace OrchardCore.MiniProfiler;

public sealed class MiniProfilerFilter : IAsyncResultFilter
{
    private readonly ILayoutAccessor _layoutAccessor;
    private readonly IAuthorizationService _authorizationService;

    public MiniProfilerFilter(
        ILayoutAccessor layoutAccessor,
        IAuthorizationService authorizationService)
    {
        _layoutAccessor = layoutAccessor;
        _authorizationService = authorizationService;
    }

    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        var viewMiniProfilerOnFrontEnd = await _authorizationService.AuthorizeAsync(context.HttpContext.User, Permissions.ViewMiniProfilerOnFrontEnd);
        var viewMiniProfilerOnBackEnd = await _authorizationService.AuthorizeAsync(context.HttpContext.User, Permissions.ViewMiniProfilerOnBackEnd);
        if (
                context.IsViewOrPageResult() &&
                (
                    (viewMiniProfilerOnFrontEnd && !AdminAttribute.IsApplied(context.HttpContext)) ||
                    (viewMiniProfilerOnBackEnd && AdminAttribute.IsApplied(context.HttpContext))
                )
            )
        {
            var layout = _layoutAccessor.Layout;
            var footerZone = layout.GetOrAddZone("Footer");

            if (footerZone is Shape shape)
            {
                shape.Add(new Shape("MiniProfiler"));
            }
        }

        await next.Invoke();
    }
}
