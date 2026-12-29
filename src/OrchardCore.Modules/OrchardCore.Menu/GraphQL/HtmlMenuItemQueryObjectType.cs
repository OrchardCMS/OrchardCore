using System.Text.Encodings.Web;
using GraphQL;
using GraphQL.Types;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Apis.GraphQL;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.Infrastructure.Html;
using OrchardCore.Menu.Models;

namespace OrchardCore.Menu.GraphQL;

public class HtmlMenuItemQueryObjectType : ObjectGraphType<HtmlMenuItemPart>
{
    public HtmlMenuItemQueryObjectType()
    {
        Name = "HtmlMenuItemPart";

        // The URL and the HTML are stored as authored, so they are made safe here like when the menu is rendered.
        Field<StringGraphType>("url")
            .Resolve(context => MenuShapes.IsSafeUrl(
                context.Source.Url,
                context.RequestServices.GetRequiredService<IHtmlSanitizerService>(),
                context.RequestServices.GetRequiredService<HtmlEncoder>())
                ? context.Source.Url
                : string.Empty);

        Field(x => x.Target, nullable: true);

        Field<StringGraphType>("html")
            .ResolveLockedAsync(ResolveHtmlAsync);
    }

    private static async ValueTask<object> ResolveHtmlAsync(IResolveFieldContext<HtmlMenuItemPart> context)
    {
        var html = context.Source.Html;

        if (string.IsNullOrEmpty(html))
        {
            return html;
        }

        var contentDefinitionManager = context.RequestServices.GetRequiredService<IContentDefinitionManager>();
        var settings = await MenuShapes.GetHtmlMenuItemPartSettingsAsync(contentDefinitionManager, context.Source.ContentItem.ContentType);

        return settings.SanitizeHtml
            ? context.RequestServices.GetRequiredService<IHtmlSanitizerService>().Sanitize(html)
            : html;
    }
}
