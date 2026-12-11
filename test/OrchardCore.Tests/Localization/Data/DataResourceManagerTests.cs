namespace OrchardCore.Localization.Data.Tests;

public sealed class DataResourceManagerTests
{
    private const string Context = "Content Types";

    [Fact]
    public void Localizer_NoSiteTranslation_UsesDefaultTranslation()
    {
        // Arrange
        var localizer = CreateLocalizer(
            defaults: new() { ["fr"] = [("Blog Post", "Billet de blog")] },
            site: []);

        CultureInfo.CurrentUICulture = new CultureInfo("fr");

        // Act
        var translation = localizer["Blog Post", Context];

        // Assert
        Assert.Equal("Billet de blog", translation.Value);
        Assert.False(translation.ResourceNotFound);
    }

    [Fact]
    public void Localizer_SiteTranslation_ReplacesDefaultTranslation()
    {
        // Arrange
        var localizer = CreateLocalizer(
            defaults: new() { ["fr"] = [("Blog Post", "Billet de blog")] },
            site: new() { ["fr"] = [("Blog Post", "Article")] });

        CultureInfo.CurrentUICulture = new CultureInfo("fr");

        // Act
        var translation = localizer["Blog Post", Context];

        // Assert
        Assert.Equal("Article", translation.Value);
    }

    [Fact]
    public void Localizer_DefaultTranslationOfSpecificCulture_PrecedesSiteTranslationOfParentCulture()
    {
        // Arrange
        var localizer = CreateLocalizer(
            defaults: new() { ["fr-CA"] = [("Blog Post", "Billet de blogue")] },
            site: new() { ["fr"] = [("Blog Post", "Article")] });

        CultureInfo.CurrentUICulture = new CultureInfo("fr-CA");

        // Act
        var translation = localizer["Blog Post", Context];

        // Assert
        Assert.Equal("Billet de blogue", translation.Value);
    }

    [Fact]
    public void Localizer_DefaultTranslationOfParentCulture_IsUsed()
    {
        // Arrange
        var localizer = CreateLocalizer(
            defaults: new() { ["fr"] = [("Blog Post", "Billet de blog")] },
            site: []);

        CultureInfo.CurrentUICulture = new CultureInfo("fr-FR");

        // Act
        var translation = localizer["Blog Post", Context];

        // Assert
        Assert.Equal("Billet de blog", translation.Value);
    }

    [Fact]
    public void Localizer_PoEntryWithoutDataPrefix_IsNotUsed()
    {
        // Arrange
        var localizationManager = new Mock<ILocalizationManager>();
        localizationManager
            .Setup(manager => manager.GetDictionary(It.IsAny<CultureInfo>()))
            .Returns<CultureInfo>(culture =>
            {
                var dictionary = new CultureDictionary(culture.Name, n => 0);
                dictionary.MergeTranslations([new CultureDictionaryRecord("Blog Post", Context, ["Billet de blog"])]);

                return dictionary;
            });

        var manager = new DataResourceManager(Mock.Of<IDataTranslationProvider>(), CreateMemoryCache(), localizationManager.Object);
        var localizer = new DataLocalizer(manager, fallBackToParentCulture: true, NullLogger.Instance);

        CultureInfo.CurrentUICulture = new CultureInfo("fr");

        // Act
        var translation = localizer["Blog Post", Context];

        // Assert
        Assert.Equal("Blog Post", translation.Value);
        Assert.True(translation.ResourceNotFound);
    }

    [Fact]
    public void Localizer_InvariantCulture_DoesNotReadPoFiles()
    {
        // Arrange
        var localizationManager = new Mock<ILocalizationManager>();
        var manager = new DataResourceManager(Mock.Of<IDataTranslationProvider>(), CreateMemoryCache(), localizationManager.Object);
        var localizer = new DataLocalizer(manager, fallBackToParentCulture: true, NullLogger.Instance);

        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;

        // Act
        var translation = localizer["Blog Post", Context];

        // Assert
        Assert.Equal("Blog Post", translation.Value);
        localizationManager.Verify(manager => manager.GetDictionary(It.IsAny<CultureInfo>()), Times.Never);
    }

    [Fact]
    public void GetDefaultString_SiteTranslationInCulture_ReturnsDefaultTranslation()
    {
        // Arrange
        var manager = CreateManager(
            defaults: new() { ["fr"] = [("Blog Post", "Billet de blog")] },
            site: new() { ["fr"] = [("Blog Post", "Article")] });

        // Act
        var translation = manager.GetDefaultString("Blog Post", Context, new CultureInfo("fr"), tryParents: true);

        // Assert
        Assert.Equal("Billet de blog", translation);
    }

    [Theory]
    [InlineData(true, "Article")]
    [InlineData(false, null)]
    public void GetDefaultString_NoDefaultTranslationInCulture_ReturnsTranslationOfParentCulture(bool tryParents, string expected)
    {
        // Arrange
        var manager = CreateManager(
            defaults: new() { ["fr"] = [("Blog Post", "Billet de blog")] },
            site: new() { ["fr"] = [("Blog Post", "Article")] });

        // Act
        var translation = manager.GetDefaultString("Blog Post", Context, new CultureInfo("fr-CA"), tryParents);

        // Assert
        Assert.Equal(expected, translation);
    }

    [Fact]
    public void GetDataTranslations_PoEntries_ReturnsDataEntriesWithoutPrefix()
    {
        // Arrange
        var dictionary = new CultureDictionary("fr", n => 0);
        dictionary.MergeTranslations(
        [
            new CultureDictionaryRecord("Blog Post", Constants.PortableObjectContextPrefix + Context, ["Billet de blog"]),
            new CultureDictionaryRecord("Save", "OrchardCore.Contents.Controllers.AdminController", ["Enregistrer"]),
            new CultureDictionaryRecord("Hello", null, ["Bonjour"]),
        ]);

        // Act
        var records = dictionary.GetDataTranslations().ToArray();

        // Assert
        var record = Assert.Single(records);
        Assert.Equal("Blog Post", record.Key.MessageId);
        Assert.Equal(Context, record.Key.Context);
        Assert.Equal(["Billet de blog"], record.Translations);
        Assert.Equal("Billet de blog", dictionary.GetDataTranslation("Blog Post", Context));
        Assert.Null(dictionary.GetDataTranslation("Save", "OrchardCore.Contents.Controllers.AdminController"));
    }

    private static DataLocalizer CreateLocalizer(
        Dictionary<string, (string Name, string Value)[]> defaults,
        Dictionary<string, (string Name, string Value)[]> site)
        => new(CreateManager(defaults, site), fallBackToParentCulture: true, NullLogger.Instance);

    /// <summary>
    /// Creates a manager whose PO files hold the <paramref name="defaults"/> and whose site holds the
    /// <paramref name="site"/> translations, by culture, in the <see cref="Context"/> context.
    /// </summary>
    private static DataResourceManager CreateManager(
        Dictionary<string, (string Name, string Value)[]> defaults,
        Dictionary<string, (string Name, string Value)[]> site)
    {
        var localizationManager = new Mock<ILocalizationManager>();
        localizationManager
            .Setup(manager => manager.GetDictionary(It.IsAny<CultureInfo>()))
            .Returns<CultureInfo>(culture =>
            {
                var dictionary = new CultureDictionary(culture.Name, n => 0);
                if (defaults.TryGetValue(culture.Name, out var translations))
                {
                    dictionary.MergeTranslations(translations.Select(t => new CultureDictionaryRecord(t.Name, Constants.PortableObjectContextPrefix + Context, [t.Value])));
                }

                return dictionary;
            });

        var translationProvider = new Mock<IDataTranslationProvider>();
        translationProvider
            .Setup(provider => provider.LoadTranslations(It.IsAny<string>(), It.IsAny<CultureDictionary>()))
            .Callback<string, CultureDictionary>((cultureName, dictionary) =>
            {
                if (site.TryGetValue(cultureName, out var translations))
                {
                    dictionary.MergeTranslations(translations.Select(t => new CultureDictionaryRecord(t.Name, Context, [t.Value])));
                }
            });

        return new DataResourceManager(translationProvider.Object, CreateMemoryCache(), localizationManager.Object);
    }

    private static MemoryCache CreateMemoryCache() => new(new MemoryCacheOptions());
}
