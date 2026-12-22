using OrchardCore.DataLocalization.Models;
using OrchardCore.Documents;

namespace OrchardCore.DataLocalization.Services.Tests;

public class TranslationsManagerTests
{
    private readonly Mock<ITranslationsManager> _translationsManager;

    public TranslationsManagerTests()
    {
        _translationsManager = new Mock<ITranslationsManager>();
        _translationsManager.Setup(tm => tm.GetTranslationsDocumentAsync())
            .ReturnsAsync(() => GetDefaultTranslationsDocument());
    }

    [Fact]
    public async Task GetTranslationsDocument_Default_Succeeds()
    {
        // Arrange & Act
        var translationsDocument = await _translationsManager.Object.GetTranslationsDocumentAsync();

        // Assert
        Assert.NotNull(translationsDocument);
        Assert.Equal(3, translationsDocument.Translations.Count);

        var spanishTranslations = translationsDocument.Translations["es"];
        var frenchTranslations = translationsDocument.Translations["fr"];

        Assert.Equal("Artículo1", spanishTranslations.First().Value);
        Assert.Equal("Article1", frenchTranslations.First().Value);
        Assert.Equal("Nombre", spanishTranslations.Last().Value);
        Assert.Equal("Nome", frenchTranslations.Last().Value);
    }

    [Fact]
    public async Task GetTranslationsDocument_GroupByContext_Succeeds()
    {
        // Arrange & Act
        var translationsDocument = await _translationsManager.Object.GetTranslationsDocumentAsync();
        var groups = translationsDocument.Translations
            .SelectMany(t => t.Value)
            .GroupBy(t => t.Context);

        // Assert
        Assert.Equal(2, groups.Count());
        Assert.StartsWith("Content Type", groups.First().Key);
        Assert.Equal(8, groups.First().Count());
        Assert.StartsWith("Content Field", groups.Last().Key);
        Assert.Equal(3, groups.Last().Count());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MoveContextAsync_SeveralCultures_MovesTheTranslationsOfTheContext(bool keepOriginals)
    {
        // Arrange
        var document = new TranslationsDocument();
        document.Translations["fr"] =
        [
            new() { Context = "Admin Menus", Key = "Old", Value = "Ancien" },
            new() { Context = "Admin Menus:Old", Key = "Blog", Value = "Carnet" },
            new() { Context = "Admin Menus:Old", Key = "Pages", Value = "Feuilles" },
            new() { Context = "Admin Menus:Old", Key = "Drafts", Value = "Brouillons" },
            new() { Context = "Admin Menus:New", Key = "Pages", Value = "Pages déjà traduites" },
            new() { Context = "Admin Menus:New", Key = "Drafts", Value = "" },
        ];
        document.Translations["de"] = [new() { Context = "Admin Menus:Old", Key = "Blog", Value = "Tagebuch" }];
        document.Translations["es"] = [new() { Context = "Content Types", Key = "Blog", Value = "Bitácora" }];

        var documentManager = new Mock<IDocumentManager<TranslationsDocument>>();
        documentManager.Setup(m => m.GetOrCreateMutableAsync(It.IsAny<Func<Task<TranslationsDocument>>>())).ReturnsAsync(document);
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        foreach (var culture in document.Translations.Keys)
        {
            memoryCache.Set("DataCultureDictionary-" + culture, new object());
        }

        // Act
        await new TranslationsManager(documentManager.Object, memoryCache).MoveContextAsync("Admin Menus:Old", "Admin Menus:New", keepOriginals);

        // Assert
        (string, string, string)[] frenchOriginals = keepOriginals
            ? [("Admin Menus:Old", "Blog", "Carnet"), ("Admin Menus:Old", "Drafts", "Brouillons"), ("Admin Menus:Old", "Pages", "Feuilles")]
            : [];

        AssertTranslations("fr",
            [
                ("Admin Menus", "Old", "Ancien"),
                ("Admin Menus:New", "Blog", "Carnet"),
                ("Admin Menus:New", "Drafts", "Brouillons"),
                ("Admin Menus:New", "Pages", "Pages déjà traduites"),
                .. frenchOriginals,
            ]);
        AssertTranslations("de", keepOriginals
            ? [("Admin Menus:New", "Blog", "Tagebuch"), ("Admin Menus:Old", "Blog", "Tagebuch")]
            : [("Admin Menus:New", "Blog", "Tagebuch")]);
        AssertTranslations("es", [("Content Types", "Blog", "Bitácora")]);

        // The translations of a culture are read again only when they changed.
        Assert.False(memoryCache.TryGetValue("DataCultureDictionary-fr", out _));
        Assert.False(memoryCache.TryGetValue("DataCultureDictionary-de", out _));
        Assert.True(memoryCache.TryGetValue("DataCultureDictionary-es", out _));

        void AssertTranslations(string culture, (string, string, string)[] expected)
            => Assert.Equal(
                expected.Order(),
                document.Translations[culture].Select(t => (t.Context, t.Key, t.Value)).Order());
    }

    private static TranslationsDocument GetDefaultTranslationsDocument()
    {
        var document = new TranslationsDocument();
        document.Translations.Add("en", new List<Translation> {
             new() {
                Context = "Content Type",
                Key = "Content Type:Article1",
                Value = "Article1",
            },
              new() {
                Context = "Content Type",
                Key = "Content Type:Article2",
                Value = "Article2",
            },
               new() {
                Context = "Content Type",
                Key = "Content Type:Article3",
                Value = "",
            },
               new() {
                Context = "Content Field",
                Key = "Content Field:Name",
                Value = "Name",
            },
        });
        document.Translations.Add("es", new List<Translation> {
             new() {
                Context = "Content Type",
                Key = "Content Type:Article1",
                Value = "Artículo1",
            },
               new() {
                Context = "Content Type",
                Key = "Content Type:Article3",
                Value = "Artículo3",
            },
               new() {
                Context = "Content Field",
                Key = "Content Field:Name",
                Value = "Nombre",
            },
        });
        document.Translations.Add("fr", new List<Translation> {
             new() {
                Context = "Content Type",
                Key = "Content Type:Article1",
                Value = "Article1",
            },
              new() {
                Context = "Content Type",
                Key = "Content Type:Article2",
                Value = "Article2",
            },
               new() {
                Context = "Content Type",
                Key = "Content Type:Article3",
                Value = "",
            },
               new() {
                Context = "Content Field",
                Key = "Content Field:Name",
                Value = "Nome",
            },
        });

        return document;
    }
}
