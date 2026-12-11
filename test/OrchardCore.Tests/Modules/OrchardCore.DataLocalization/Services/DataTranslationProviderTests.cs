using OrchardCore.DataLocalization.Models;
using OrchardCore.Documents;
using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Configuration;
using OrchardCore.Localization;
using OrchardCore.Localization.Data;
using DataLocalizationStartup = OrchardCore.DataLocalization.Startup;
using LocalizationStartup = OrchardCore.Localization.Startup;

namespace OrchardCore.DataLocalization.Services.Tests;

public sealed class DataTranslationProviderTests
{
    private const string Context = "Content Types";

    [Fact]
    public void LoadTranslations_BlankValue_KeepsDefaultTranslation()
    {
        // Arrange
        var document = new TranslationsDocument();
        document.Translations["fr"] =
        [
            new Translation { Context = Context, Key = "Blog Post", Value = string.Empty },
            new Translation { Context = Context, Key = "Page", Value = "Page du site" },
        ];

        var provider = new DataTranslationProvider(CreateScopeFactory(document));

        var dictionary = new CultureDictionary("fr", n => 0);
        dictionary.MergeTranslations([new CultureDictionaryRecord("Blog Post", Context, ["Billet de blog"])]);

        // Act
        provider.LoadTranslations("fr", dictionary);

        // Assert
        Assert.Equal("Billet de blog", dictionary[CultureDictionaryRecord.GetKey("Blog Post", Context)]);
        Assert.Equal("Page du site", dictionary[CultureDictionaryRecord.GetKey("Page", Context)]);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void ConfigureServices_LocalizationStartups_RegisterDataLocalizer(bool dataLocalizationEnabled, bool dataLocalizationFirst)
    {
        // Arrange
        var services = CreateTenantServices();

        // Act
        if (dataLocalizationEnabled && dataLocalizationFirst)
        {
            new DataLocalizationStartup().ConfigureServices(services);
        }

        new LocalizationStartup().ConfigureServices(services);

        if (dataLocalizationEnabled && !dataLocalizationFirst)
        {
            new DataLocalizationStartup().ConfigureServices(services);
        }

        // Assert
        using var serviceProvider = services.BuildServiceProvider(validateScopes: true);

        Assert.IsType<DataLocalizer>(serviceProvider.GetRequiredService<IDataLocalizer>());

        var translationProvider = serviceProvider.GetRequiredService<IDataTranslationProvider>();
        Assert.Equal(dataLocalizationEnabled, translationProvider is DataTranslationProvider);
    }

    /// <summary>
    /// Creates the services that a tenant has before the startups of its features run: the no-op data localizer of the
    /// host, and what the PO file localization of the Localization feature depends on.
    /// </summary>
    private static ServiceCollection CreateTenantServices()
    {
        var services = new ServiceCollection();

        services.AddOptions();
        services.AddLogging();
        services.AddMemoryCache();

        services.TryAddSingleton<IDataLocalizerFactory, NullDataLocalizerFactory>();
        services.TryAddTransient(sp => sp.GetRequiredService<IDataLocalizerFactory>().Create());

        services.Configure<ShellOptions>(options =>
        {
            options.ShellsApplicationDataPath = "App_Data";
            options.ShellsContainerName = "Sites";
        });

        services.AddSingleton(new ShellSettings { Name = ShellSettings.DefaultShellName });
        services.AddSingleton<IShellConfiguration>(new ShellConfiguration(new ConfigurationBuilder().Build()));
        services.AddSingleton(Mock.Of<IExtensionManager>());
        services.AddSingleton(Mock.Of<IHostEnvironment>(environment => environment.ContentRootFileProvider == new NullFileProvider()));

        return services;
    }

    private static IServiceScopeFactory CreateScopeFactory(TranslationsDocument document)
    {
        var documentManager = new Mock<IDocumentManager<TranslationsDocument>>();
        documentManager
            .Setup(manager => manager.GetOrCreateImmutableAsync(It.IsAny<Func<Task<TranslationsDocument>>>()))
            .ReturnsAsync(document);

        return new ServiceCollection()
            .AddMemoryCache()
            .AddSingleton(documentManager.Object)
            .AddScoped<TranslationsManager>()
            .BuildServiceProvider()
            .GetRequiredService<IServiceScopeFactory>();
    }
}
