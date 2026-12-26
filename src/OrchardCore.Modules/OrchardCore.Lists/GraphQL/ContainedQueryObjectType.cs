using GraphQL.Types;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using OrchardCore.Apis.GraphQL;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.GraphQL;
using OrchardCore.ContentManagement.GraphQL.Queries.Types;
using OrchardCore.Lists.Models;

namespace OrchardCore.Lists.GraphQL;

public class ContainedQueryObjectType : ObjectGraphType<ContainedPart>
{
    public ContainedQueryObjectType(IStringLocalizer<ContainedQueryObjectType> S)
    {
        Name = nameof(ContainedPart);
        Description = S["Represents a link to the parent content item and the order in which the current content item is represented."];

        Field(x => x.ListContentItemId);

        Field<ContentItemInterface, ContentItem>("listContentItem")
           .Description(S["the parent list content item"])
           .ResolveLockedAsync(async x =>
           {
               var contentItemId = x.Source.ListContentItemId;
               var contentManager = x.RequestServices.GetService<IContentManager>();

               var contentItem = await contentManager.GetAsync(contentItemId);

               return await x.GetViewableContentItemAsync(contentItem);
           });

        Field(x => x.ListContentType)
            .Description(S["the content type of the list owning the current content item."]);

        Field(x => x.ListPartName, nullable: true)
            .Description(S["the name of the list part owning the current content item. When it's empty, the content item belongs to the one named 'ListPart'."]);

        Field(x => x.Order)
            .Description(S["the order of the current content item in the list."]);
    }
}
