using System.Text.Encodings.Web;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Title;
using OrchardCore.Liquid;
using OrchardCore.Modules;
using OrchardCore.Settings;

namespace OrchardCore.DisplayManagement.Shapes;

[Feature(Application.DefaultFeatureId)]
public sealed class PageTitleShapes : IShapeAttributeProvider
{
    [Shape]
    public static async ValueTask PageTitle(ShapeRenderContext context)
    {
        var siteSettings = await context.Services.GetRequiredService<ISiteService>().GetSiteSettingsAsync();

        // We must return a page title so if the format setting is blank just use the current title unformatted
        if (string.IsNullOrWhiteSpace(siteSettings.PageTitleFormat))
        {
            context.Write(context.Services.GetRequiredService<IPageTitleBuilder>().GenerateTitle(null));

            return;
        }

        var liquidTemplateManager = context.Services.GetRequiredService<ILiquidTemplateManager>();

        context.Write(await liquidTemplateManager.RenderHtmlContentAsync(siteSettings.PageTitleFormat, context.HtmlEncoder));
    }
}
