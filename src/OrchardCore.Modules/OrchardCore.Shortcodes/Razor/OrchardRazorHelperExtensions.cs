using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display;
using OrchardCore.DisplayManagement;
using OrchardCore.Shortcodes.Services;
using Shortcodes;

#pragma warning disable CA1050 // Declare types in namespaces
public static class ShortcodesOrchardRazorHelperExtensions
#pragma warning restore CA1050 // Declare types in namespaces
{
    /// <summary>
    /// Processes shortcodes contained inside html.
    /// </summary>
    /// <param name="orchardHelper">The <see cref="IOrchardHelper"/>.</param>
    /// <param name="html">The html string contained shortcodes.</param>
    /// <param name="model">The shape, or the view model that implements <see cref="IContent"/>, whose content item is available to the shortcodes.</param>
    public static async Task<IHtmlContent> ShortcodesToHtmlAsync(this IOrchardHelper orchardHelper, string html, object model = null)
    {
        var shortcodeService = orchardHelper.HttpContext.RequestServices.GetRequiredService<IShortcodeService>();

        var context = new Context
        {
            // Retrieve the 'ContentItem' from the ambient view model.
            ["ContentItem"] = model switch
            {
                Shape shape => shape.GetContentItem(),
                IContent content => content.ContentItem,
                _ => null,
            },
        };

        html = await shortcodeService.ProcessAsync(html, context);

        return new HtmlString(html);
    }
}
