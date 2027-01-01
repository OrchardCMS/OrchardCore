using Microsoft.Extensions.DependencyInjection;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.ContentManagement.Records;
using OrchardCore.Data.Migration;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Lists.Helpers;
using OrchardCore.Lists.Indexes;
using OrchardCore.Lists.Models;
using YesSql;
using YesSql.Sql;

namespace OrchardCore.Lists;

public sealed class Migrations : DataMigration
{
    private readonly IContentDefinitionManager _contentDefinitionManager;

    public Migrations(IContentDefinitionManager contentDefinitionManager)
    {
        _contentDefinitionManager = contentDefinitionManager;
    }

    public async Task<int> CreateAsync()
    {
        await _contentDefinitionManager.AlterPartDefinitionAsync("ListPart", builder => builder
            .Attachable()
            .Reusable()
            .WithDescription("Add a list behavior."));

        await SchemaBuilder.CreateMapIndexTableAsync<ContainedPartIndex>(table => table
            .Column<string>("ContentItemId", column => column.WithLength(26))
            .Column<string>("ListContentItemId", column => column.WithLength(26))
            .Column<string>("DisplayText", column => column.WithLength(ContainedPartIndex.MaxDisplayTextSize))
            .Column<int>("Order")
            .Column<string>("ListContentType")
            .Column<string>("ListPartName")
            .Column<bool>("Published")
            .Column<bool>("Latest")

        );

        await SchemaBuilder.AlterIndexTableAsync<ContainedPartIndex>(table => table
            .CreateIndex("IDX_ContainedPartIndex_DocumentId",
                "Id",
                "DocumentId",
                "ContentItemId",
                "ListContentItemId",
                "DisplayText",
                "Order",
                "ListContentType",
                "Published",
                "Latest")
        );

        // Shortcut other migration steps on new content definition schemas.
        return 5;
    }

    // Migrate PartSettings. This only needs to run on old content definition schemas.
    // This code can be removed in a later version.
    public async Task<int> UpdateFrom1Async()
    {
        await _contentDefinitionManager.MigratePartSettingsAsync<ListPart, ListPartSettings>();

        return 2;
    }

    // This code can be removed in a later version.
    public async Task<int> UpdateFrom2Async()
    {
        await SchemaBuilder.AlterIndexTableAsync<ContainedPartIndex>(table => table
            .CreateIndex("IDX_ContainedPartIndex_DocumentId",
            "DocumentId",
            "ListContentItemId",
            "Order")
        );

        return 3;
    }

    // This code can be removed in a later version.
    public async Task<int> UpdateFrom3Async()
    {
        await SchemaBuilder.AlterIndexTableAsync<ContainedPartIndex>(table => table
            .AddColumn<string>("ContentItemId", column => column.WithLength(26))
        );

        await SchemaBuilder.AlterIndexTableAsync<ContainedPartIndex>(table => table
            .AddColumn<string>("ListContentType")
        );

        await SchemaBuilder.AlterIndexTableAsync<ContainedPartIndex>(table => table
            .AddColumn<string>("DisplayText", column => column.WithLength(ContainedPartIndex.MaxDisplayTextSize))
        );

        await SchemaBuilder.AlterIndexTableAsync<ContainedPartIndex>(table => table
            .AddColumn<bool>("Published")
        );

        await SchemaBuilder.AlterIndexTableAsync<ContainedPartIndex>(table => table
            .AddColumn<bool>("Latest")
        );
        await SchemaBuilder.AlterIndexTableAsync<ContainedPartIndex>(table => table
            .DropIndex("IDX_ContainedPartIndex_DocumentId")
        );

        await SchemaBuilder.AlterIndexTableAsync<ContainedPartIndex>(table => table
            .CreateIndex("IDX_ContainedPartIndex_DocumentId",
                "Id",
                "DocumentId",
                "ContentItemId",
                "ListContentItemId",
                "DisplayText",
                "Order",
                "ListContentType",
                "Published",
                "Latest")
        );

        return 4;
    }

    // This code can be removed in a later version.
    public async Task<int> UpdateFrom4Async()
    {
        await _contentDefinitionManager.AlterPartDefinitionAsync("ListPart", builder => builder.Reusable());

        await SchemaBuilder.AlterIndexTableAsync<ContainedPartIndex>(table => table
            .AddColumn<string>("ListPartName")
        );

        // Defer this until the new column can be queried.
        ShellScope.AddDeferredTask(AssignNamedListPartsAsync);

        return 5;
    }

    // The existing items don't specify a list part, which stands for the one named 'ListPart'. This is right for the content types
    // that only have this one, like a blog, so their items are left untouched. Only the items of the content types that already have
    // named list parts are assigned to a list, based on the content types it accepts.
    private static async Task AssignNamedListPartsAsync(ShellScope scope)
    {
        var contentDefinitionManager = scope.ServiceProvider.GetRequiredService<IContentDefinitionManager>();
        var session = scope.ServiceProvider.GetRequiredService<ISession>();

        foreach (var definition in await contentDefinitionManager.ListTypeDefinitionsAsync())
        {
            if (definition.GetListParts().All(part => part.Name == nameof(ListPart)))
            {
                continue;
            }

            var containers = await session.QueryIndex<ContentItemIndex>(x => x.ContentType == definition.Name && (x.Latest || x.Published)).ListAsync();

            foreach (var containerId in containers.Select(container => container.ContentItemId).Distinct())
            {
                var contentItems = await session.Query<ContentItem, ContainedPartIndex>(x => x.ListContentItemId == containerId && x.ListPartName == null).ListAsync();

                foreach (var contentItem in contentItems)
                {
                    var listPart = definition.GetListPartFor(contentItem.ContentType);

                    if (listPart.Name == nameof(ListPart))
                    {
                        continue;
                    }

                    contentItem.Alter<ContainedPart>(part => part.ListPartName = listPart.Name);
                    await session.SaveAsync(contentItem);
                }
            }
        }
    }
}
