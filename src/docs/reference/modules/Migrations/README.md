---
packages:
  - OrchardCore.Data.YesSql.Abstractions
---

# Data migrations

## Configuring data migration

Data Migration classes can be used to alter the content type definitions (like by adding new __types__, or configuring their __parts__ and __fields__),
initializing recipes or creating indices.

To implement a migration, your class should inherit from the DataMigration class. The initial migration method must be named `public int Create()` or `public Task<int> CreateAsync()`, and it should return a number (e.g., 1). Subsequent migrations should adhere to the convention public int `UpdateFromX()` or `public Task<int> UpdateFromXAsync()`, where `X` represents the number returned by the last migration method. The migration process strictly follows this chain: for instance, `UpdateFrom4()` will only execute if the last migration returned the number `4`. It is crucial not to modify these numbers afterward, as doing so may disrupt migrations for other tenants.

Migrations are executed automatically on application start.

The following example showcases three different data migrations (recipe migration, creating a map index, creating content type and updating content type).

```csharp
using System.Threading.Tasks;
using Members.Indexes;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.Data.Migration;
using OrchardCore.Recipes.Services;
using YesSql.Sql;

namespace Members;

public sealed class Migrations : DataMigration
{
    private readonly IRecipeMigrator _recipeMigrator;
    private readonly IContentDefinitionManager _contentDefinitionManager;

    public Migrations(
        IRecipeMigrator recipeMigrator, 
        IContentDefinitionManager contentDefinitionManager)
    {
        _recipeMigrator = recipeMigrator;
        _contentDefinitionManager = contentDefinitionManager;
    }

    public async Task<int> CreateAsync()
    {
        await _recipeMigrator.ExecuteAsync("init.recipe.json", this);

        return 1;
    }

    public async Task<int> UpdateFrom1Async()
    {
        await SchemaBuilder.CreateMapIndexTableAsync<MemberIndex>(table =>
        {
            // Make sure to set column length, otherwise migration will not work for all databases
            table.Column<string>(nameof(MemberIndex.SocialSecurityNumber), column => column.WithLength(11))
            .Column<string>(nameof(MemberIndex.Name), column => column.WithLength(26))
            .Column<string>(nameof(MemberIndex.Surname), column => column.WithLength(26))
        });
            
        // This will create index on the sql table itself, 
        // which will make fetches by 'SocialSecurityNumber' column faster
        await SchemaBuilder.AlterIndexTableAsync<MemberIndex>(table => table
            .CreateIndex("IDX_MemberIndex_SocialSecurityNumber",
                "SocialSecurityNumber")
        );
        return 2;
    }

    public Task<int> UpdateFrom2Async()
    {
        await _contentDefinitionManager.AlterTypeDefinitionAsync("Product", type => type
            // Content items of this type can have drafts
            .Draftable()
            // Content items versions of this type are versionable
            .Versionable()
            // This content type appears in the New menu section
            .Creatable()
            // Permissions can be applied specifically to instances of this type
            .Securable()
        );
        return 3;
    }

    public Task<int> UpdateFrom3Async()
    {
        await _contentDefinitionManager.AlterTypeDefinitionAsync("Product", type => type
            .WithPart("TitlePart")
        );
        return 4;
    }
}
```

## Additional information

Please refer to separate sections for more details on data migrations:

- [Data migration of content types](../ContentTypes/README.md#migrations)
- [Data migration of recipes](../Recipes/README.md#recipe-migrations)

## Videos

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/bayT58i7DVY" title="Developing the basics of an Orchard Core content part and content type  - Dojo Course 3 (28)" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/mN4H6hIBzWI" title="Creating a custom Orchard Core widget - Dojo Course 3 (31)" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share" allowfullscreen></iframe>

This video defines content types in code, with migrations and recipes.

<!-- video:content-definitions-in-code -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/NvF7c7HLinc" title="Content Definitions in Code: Migrations and Recipes" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video creates and updates your module's data with migrations.

<!-- video:data-migrations -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/_e0KnB-ODEc" title="Data Migrations: Create and Update Your Module's Data" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
