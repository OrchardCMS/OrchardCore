using Microsoft.Extensions.Localization;
using OrchardCore.Admin;
using OrchardCore.ContentManagement.Metadata.Builders;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.ContentTypes;
using OrchardCore.ContentTypes.Models;
using OrchardCore.ContentTypes.Services;
using OrchardCore.Localization;
using OrchardCore.Localization.Data;

namespace OrchardCore.Tests.Modules.OrchardCore.ContentTypes;

public sealed class CategoryGroupingProviderTests
{
    [Fact]
    public async Task GroupAsync_TypesWithoutCategory_ComeLast()
    {
        var groups = await GroupAsync([("Page", null), ("Image", "Media"), ("Article", " "), ("Bag", "Layout")]);

        Assert.Equal(["Layout", "Media", "Uncategorized"], groups.Select(group => group.Title));
        Assert.Equal(["Page", "Article"], GetNames(groups[^1]));
    }

    [Fact]
    public async Task GroupAsync_CategoriesWithDifferentCase_ShareOneGroup()
    {
        var groups = await GroupAsync([("Bag", "Layout"), ("Image", "Media"), ("Flow", "layout ")]);

        Assert.Equal(["Layout", "Media"], groups.Select(group => group.Title));
        Assert.Equal(["Bag", "Flow"], GetNames(groups[0]));
    }

    [Fact]
    public async Task GroupAsync_TranslatedCategories_ShowsAndSortsTranslations()
    {
        var groups = await GroupAsync(
            [("Bag", "Layout"), ("Image", "Media")],
            new Dictionary<string, string> { ["Layout"] = "Présentation", ["Media"] = "Médias" });

        Assert.Equal(["Médias", "Présentation"], groups.Select(group => group.Title));
        Assert.Equal(["Media", "Layout"], groups.Select(group => group.Key));
    }

    private static async Task<IReadOnlyList<AdminListGroup>> GroupAsync(
        (string Name, string Category)[] types, Dictionary<string, string> translations = null)
    {
        var dataLocalizer = new Mock<IDataLocalizer>();
        dataLocalizer
            .Setup(localizer => localizer[It.IsAny<string>(), DataLocalizationContext.ContentType])
            .Returns((string name, string context) => new DataLocalizedString(context, name, translations?.GetValueOrDefault(name) ?? name));

        var provider = new CategoryGroupingProvider(
            dataLocalizer.Object, new StringLocalizer<CategoryGroupingProvider>(new NullStringLocalizerFactory()));

        return await provider.GroupAsync(types.Select(type => new ContentTypeEntry
        {
            Name = type.Name,
            DisplayName = type.Name,
            TypeDefinition = new ContentTypeDefinitionBuilder().WithName(type.Name).WithCategory(type.Category).Build(),
        }), TestContext.Current.CancellationToken);
    }

    private static IEnumerable<string> GetNames(AdminListGroup group)
        => group.Source.Cast<ContentTypeEntry>().Select(entry => entry.Name);
}
