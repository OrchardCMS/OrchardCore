using GraphQL;
using GraphQL.DataLoader;
using GraphQL.Types;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using OrchardCore.Apis.GraphQL;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.GraphQL;
using OrchardCore.ContentManagement.GraphQL.Queries.Types;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Records;
using OrchardCore.Lists.Helpers;
using OrchardCore.Lists.Indexes;
using OrchardCore.Lists.Models;
using YesSql;
using YesSql.Services;

namespace OrchardCore.Lists.GraphQL;

public class ListQueryObjectType : ObjectGraphType<ListPart>
{
    public ListQueryObjectType(IStringLocalizer<ListQueryObjectType> S)
    {
        Name = "ListPart";
        Description = S["Represents a collection of content items."];

        Field<ListGraphType<ContentItemInterface>, IEnumerable<ContentItem>>("contentItems")
            .Description(S["the content items"])
            .Argument<IntGraphType>("first", S["the first n elements (10 by default)"], config => config.DefaultValue = 10)
            .Argument<IntGraphType>("skip", S["the number of elements to skip"], config => config.DefaultValue = 0)
            // Important to use ResolveLockedAsync to prevent concurrency error on database query, when using nested content items with List part
            .ResolveLockedAsync(async g =>
            {
                var serviceProvider = g.RequestServices;
                var session = serviceProvider.GetService<ISession>();
                var accessor = serviceProvider.GetRequiredService<IDataLoaderContextAccessor>();
                var listPartName = await GetListPartNameAsync(g.Source, serviceProvider.GetRequiredService<IContentDefinitionManager>());

                var dataLoader = accessor.Context.GetOrAddCollectionBatchLoader<string, ContentItem>($"ContainedPublishedContentItems{listPartName}",
                   x => LoadPublishedContentItemsForListAsync(x, listPartName, session, g.GetArgument<int>("skip"), g.GetArgument<int>("first")));

                var contentItems = await dataLoader.LoadAsync(g.Source.ContentItem.ContentItemId).GetResultAsync();

                // Filter after loading, since the cache of the data loader is shared by all the users.
                return await g.FilterViewableContentItemsAsync(contentItems);
            });
    }

    private static async Task<ILookup<string, ContentItem>> LoadPublishedContentItemsForListAsync(IEnumerable<string> contentItemIds, string listPartName, ISession session, int skip, int count)
    {
        if (contentItemIds is null || !contentItemIds.Any())
        {
            return new Dictionary<string, ContentItem>().ToLookup(k => k.Key, v => v.Value);
        }

        var query = await session.Query<ContentItem>()
                                 .With<ContentItemIndex>(ci => ci.Published)
                                 .With<ContainedPartIndex>(cp => cp.ListContentItemId.IsIn(contentItemIds))
                                 .WithListPart(listPartName)
                                 .OrderBy(o => o.Order)
                                 .Skip(skip)
                                 .Take(count)
                                 .ListAsync();

        return query.ToLookup(k => k.TryGet<ContainedPart>(out var cp) ? cp.ListContentItemId : null);
    }

    // A part doesn't know its name, which is needed to filter its items when the content type has several list parts.
    private static async Task<string> GetListPartNameAsync(ListPart listPart, IContentDefinitionManager contentDefinitionManager)
    {
        var definition = await contentDefinitionManager.GetTypeDefinitionAsync(listPart.ContentItem.ContentType);

        return definition?.GetListParts()
            .FirstOrDefault(part => ReferenceEquals(listPart.ContentItem.Get<ListPart>(part.Name), listPart))
            ?.GetFilterName();
    }
}
