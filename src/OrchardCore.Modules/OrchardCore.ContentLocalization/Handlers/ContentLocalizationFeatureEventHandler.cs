using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Scope;

namespace OrchardCore.ContentLocalization.Handlers;

internal sealed class ContentLocalizationFeatureEventHandler : FeatureEventHandler
{
    internal IHtmlLocalizer H;

    public override Task EnablingAsync(IFeatureInfo feature)
    {
        if (feature.Id == "OrchardCore.ContentLocalization")
        {
            return NotifyContentLocalizationFeatureEnabledAsync();
        }

        return base.EnablingAsync(feature);
    }

    private async Task NotifyContentLocalizationFeatureEnabledAsync()
    {
        var notifier = ShellScope.Services.GetService<INotifier>();
        var httpContext = ShellScope.Services.GetService<IHttpContextAccessor>()?.HttpContext;

        // A notification is only displayed by the response of a request.
        if (notifier is null || httpContext is null)
        {
            return;
        }

        H ??= ShellScope.Services.GetRequiredService<IHtmlLocalizer<ContentLocalizationFeatureEventHandler>>();

        // The page doesn't exist yet when the 'OrchardCore.ContentTypes' feature is being enabled as a dependency.
        var contentTypesUrl = ShellScope.Services.GetRequiredService<LinkGenerator>()
            .GetPathByAction(httpContext, "List", "Admin", new { area = "OrchardCore.ContentTypes" });

        await notifier.InformationAsync(contentTypesUrl is null
            ? H["To localize content, add the 'Localization' part to the content types you want to localize."]
            : H["To localize content, add the 'Localization' part to the <a href=\"{0}\" class=\"text-reset text-decoration-underline\">content types</a> you want to localize.", contentTypesUrl]);
    }
}
