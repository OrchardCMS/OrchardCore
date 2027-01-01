using System.Text.Json.Nodes;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Builders;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.Contents.Services;
using OrchardCore.Localization.Data;

namespace OrchardCore.DataLocalization.Services.Tests;

public class DataLocalizationProviderTests
{
    [Fact]
    public async Task ContentTypeDataLocalizationProvider_GetLocalizedStrings_Succeeds()
    {
        var contentDefinitionManager = new Mock<IContentDefinitionManager>();
        contentDefinitionManager.Setup(cds => cds.ListTypeDefinitionsAsync())
            .ReturnsAsync(() => new List<ContentTypeDefinition> {
                new("Article", "Article"),
                new("BlogPost", "BlogPost"),
                new("News", "News"),
            });
        var dataLocalizationProvider = new ContentTypeDataLocalizationProvider(contentDefinitionManager.Object);
        var localizedStrings = await dataLocalizationProvider.GetDescriptorsAsync();

        Assert.Equal(3, localizedStrings.Count());
        Assert.True(localizedStrings.All(s => s.Context == "Content Types"));
    }

    [Fact]
    public async Task ContentTypeDataLocalizationProvider_PartsWithDisplayNames_ListsEachNameOnce()
    {
        var titlePart = new ContentPartDefinitionBuilder().Named("TitlePart").WithDisplayName("Subject").Build();
        var bagPart = new ContentPartDefinitionBuilder().Named("BagPart").Reusable().Build();
        var blogPostPart = new ContentPartDefinitionBuilder().Named("BlogPost").Build();

        var contentDefinitionManager = new Mock<IContentDefinitionManager>();
        contentDefinitionManager.Setup(cds => cds.ListTypeDefinitionsAsync())
            .ReturnsAsync(() => new List<ContentTypeDefinition>
            {
                new ContentTypeDefinitionBuilder()
                    .WithName("BlogPost")
                    .WithDisplayName("Blog Post")
                    .WithCategory("Publishing")
                    .WithPart("BlogPost", blogPostPart, part => { })
                    .WithPart("TitlePart", titlePart, part => part.WithDisplayName("Title"))
                    .WithPart("Services", bagPart, part => part.WithDisplayName("Our services"))
                    .Build(),
                new ContentTypeDefinitionBuilder()
                    .WithName("Page")
                    .WithDisplayName("Page")
                    .WithPart("TitlePart", titlePart, part => { })
                    .Build(),
            });

        var dataLocalizationProvider = new ContentTypeDataLocalizationProvider(contentDefinitionManager.Object);
        var localizedStrings = await dataLocalizationProvider.GetDescriptorsAsync();

        Assert.Equal(["Blog Post", "Publishing", "Title", "Subject", "Our services", "Bag", "Page"], localizedStrings.Select(s => s.Name));
        Assert.All(localizedStrings, s => Assert.Equal("Content Types", s.Context));
    }

    [Fact]
    public async Task ContentFieldDataLocalizationProvider_GetLocalizedStrings_Succeeds()
    {
        var contentDefinitionManager = new Mock<IContentDefinitionManager>();
        contentDefinitionManager.Setup(cds => cds.ListTypeDefinitionsAsync())
            .ReturnsAsync(() => new List<ContentTypeDefinition>
            {
                CreateContentTypeDefinition("BlogPost", "Blog Post", ["Title", "Body", "Author"]),
                CreateContentTypeDefinition("Person", "Person",  ["FirstName", "LastName"]),
            });
        var dataLocalizationProvider = new ContentFieldDataLocalizationProvider(contentDefinitionManager.Object);
        var localizedStrings = await dataLocalizationProvider.GetDescriptorsAsync();

        Assert.Equal(5, localizedStrings.Count());

        var localizedStringGroups = localizedStrings
            .GroupBy(s => s.Context.Split(Constants.ContextSeparator).Last())
            .ToList();

        Assert.Equal(2, localizedStringGroups.Count);
        Assert.Equal("BlogPost", localizedStringGroups.ElementAt(0).Key);
        Assert.Equal("Person", localizedStringGroups.ElementAt(1).Key);
        Assert.Equal(3, localizedStringGroups.ElementAt(0).Count());
        Assert.Equal(2, localizedStringGroups.ElementAt(1).Count());
    }

    private static ContentTypeDefinition CreateContentTypeDefinition(string name, string displayName, string[] fields)
    {
        var contentPartFieldDefinitions = new List<ContentPartFieldDefinition>();
        var settings = new JsonObject();

        foreach (var field in fields)
        {
            contentPartFieldDefinitions.Add(new ContentPartFieldDefinition(new ContentFieldDefinition(field), field, settings));
        }

        return new ContentTypeDefinition(
            name,
            displayName,
            new List<ContentTypePartDefinition>
            {
                new(name, new ContentPartDefinition(name, contentPartFieldDefinitions, settings), settings),
            },
            settings);
    }
}
