using System.Text.Encodings.Web;
using GraphQL.Types;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Infrastructure.Html;
using OrchardCore.Menu.Models;

namespace OrchardCore.Menu.GraphQL;

public class LinkMenuItemQueryObjectType : ObjectGraphType<LinkMenuItemPart>
{
    public LinkMenuItemQueryObjectType()
    {
        Name = "LinkMenuItemPart";

        // The URL is stored as authored, so an unsafe one is replaced here like when the menu is rendered.
        Field<StringGraphType>("url")
            .Resolve(context => MenuShapes.IsSafeUrl(
                context.Source.Url,
                context.RequestServices.GetRequiredService<IHtmlSanitizerService>(),
                context.RequestServices.GetRequiredService<HtmlEncoder>())
                ? context.Source.Url
                : string.Empty);
    }
}
