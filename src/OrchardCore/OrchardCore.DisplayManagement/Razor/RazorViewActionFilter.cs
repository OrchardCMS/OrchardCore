using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.DisplayManagement.Layout;
using OrchardCore.DisplayManagement.Theming;
using OrchardCore.Environment.Shell;
using OrchardCore.Settings;

namespace OrchardCore.DisplayManagement.Razor;

/// <summary>
/// Inject commonly used data through an HttpContext feature <see cref="RazorViewFeature"/> such that
/// e.g a <see cref="RazorPage"/> can reuse them when it's executed.
/// </summary>
public sealed class RazorViewActionFilter : IAsyncViewActionFilter
{
    public Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        static async Task Awaited(Task task, ActionExecutionDelegate next)
        {
            await task;
            await next();
        }

        var task = OnActionExecutionAsync(context);
        return !task.IsCompletedSuccessfully
            ? Awaited(task, next)
            : next();
    }

    public Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
    {
        static async Task Awaited(Task task, PageHandlerExecutionDelegate next)
        {
            await task;
            await next();
        }

        var task = OnActionExecutionAsync(context);
        return !task.IsCompletedSuccessfully
            ? Awaited(task, next)
            : next();
    }

    public Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext context)
    {
        return Task.CompletedTask;
    }

    // Used as a service when we create a fake 'ActionContext'.
    public Task OnActionExecutionAsync(ActionContext context)
    {
        var razorViewFeature = context.HttpContext.Features.Get<RazorViewFeature>();

        if (razorViewFeature is null)
        {
            razorViewFeature = new RazorViewFeature();
            context.HttpContext.Features.Set(razorViewFeature);
        }

        var services = context.HttpContext.RequestServices;

        razorViewFeature.ThemeLayout ??= services.GetService<ILayoutAccessor>()?.Layout;

        return razorViewFeature.Site is null || razorViewFeature.Theme is null
            ? InitializeAsync(razorViewFeature, services)
            : Task.CompletedTask;
    }

    private static async Task InitializeAsync(RazorViewFeature razorViewFeature, IServiceProvider services)
    {
        if (razorViewFeature.Site is null)
        {
            var shellSettings = services.GetService<ShellSettings>();
            var siteService = services.GetService<ISiteService>();

            // 'ISiteService' may be null during a setup and can't be used if the tenant is 'Uninitialized'.
            if (siteService is not null && !shellSettings.IsUninitialized())
            {
                razorViewFeature.Site = await siteService.GetSiteSettingsAsync();
            }
        }

        if (razorViewFeature.Theme is null && services.GetService<IThemeManager>() is { } themeManager)
        {
            razorViewFeature.Theme = await themeManager.GetThemeAsync();
        }
    }
}
