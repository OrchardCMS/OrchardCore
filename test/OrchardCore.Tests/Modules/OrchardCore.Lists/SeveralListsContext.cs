using OrchardCore.Apis.GraphQL;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.Lists.Models;
using OrchardCore.Tests.Apis.Context;
using CommonPermissions = OrchardCore.Contents.CommonPermissions;

namespace OrchardCore.Tests.Modules.OrchardCore.Lists;

/// <summary>
/// A site with a magazine, whose content type has several list parts.
/// </summary>
public sealed class SeveralListsContext : SiteContext
{
    public const string ListId = "magazine";

    public SeveralListsContext()
    {
        this.WithPermissionsContext(new PermissionsContext
        {
            UsePermissionsContext = true,
            AuthorizedPermissions = [GraphQLPermissions.ExecuteGraphQL, CommonPermissions.ViewContent],
        });
    }

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();

        await UsingTenantScopeAsync(async scope =>
        {
            var definitionManager = scope.ServiceProvider.GetRequiredService<IContentDefinitionManager>();
            await definitionManager.AlterTypeDefinitionAsync("Magazine", type => type
                .WithPart(nameof(ListPart), part => part.WithSettings(new ListPartSettings { ContainedContentTypes = ["BlogPost"] }))
                .WithPart("Articles", nameof(ListPart), part => part.WithDisplayName("Articles").WithSettings(new ListPartSettings { ContainedContentTypes = ["Article", "BlogPost"] }))
                .WithPart("News", nameof(ListPart), part => part.WithDisplayName("News").WithSettings(new ListPartSettings { ContainedContentTypes = ["Page"] })));
        });

        await UsingTenantScopeAsync(async scope =>
        {
            var contentManager = scope.ServiceProvider.GetRequiredService<IContentManager>();
            var magazine = await contentManager.NewAsync("Magazine");
            magazine.ContentItemId = ListId;
            magazine.DisplayText = "Magazine";
            await contentManager.CreateAsync(magazine);

            await CreateItemAsync(contentManager, "Default 1", "BlogPost", nameof(ListPart), 10);
            await CreateItemAsync(contentManager, "Default 2", "BlogPost", nameof(ListPart), 11);
            await CreateItemAsync(contentManager, "Unassigned", "BlogPost", null, 12);
            await CreateItemAsync(contentManager, "Article 1", "BlogPost", "Articles", 13);
            await CreateItemAsync(contentManager, "Article 2", "BlogPost", "Articles", 14);
        });
    }

    public static async Task<ContentItem> CreateItemAsync(IContentManager contentManager, string displayText, string contentType, string listPartName, int order = 0, string containerContentType = "Magazine")
    {
        var contentItem = await contentManager.NewAsync(contentType);
        contentItem.DisplayText = displayText;
        contentItem.Alter<ContainedPart>(part =>
        {
            part.ListContentItemId = ListId;
            part.ListContentType = containerContentType;
            part.ListPartName = listPartName;
            part.Order = order;
        });

        await contentManager.CreateAsync(contentItem);

        return contentItem;
    }
}
