using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Shell;
using OrchardCore.Localization.Data;

namespace OrchardCore.DataLocalization.Services.Tests;

/// <summary>
/// Tests the tab and card provider that the Data Localization module registers, through its startup, as it is
/// internal.
/// </summary>
public sealed class TabAndCardLocalizationDataProvidersTests
{
    [Fact]
    public async Task GetDescriptorsAsync_PlacementFile_ListsTheTabsAndCardsOfAllItsRules()
    {
        // Arrange
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("n"));
        Directory.CreateDirectory(Path.Combine(root, "Module"));
        await File.WriteAllTextAsync(Path.Combine(root, "Module", "placement.json"), """
            {
                "TextField": [ { "place": "Parts:1#Settings;1%Metadata" }, { "place": "Parts:2" } ],
                "TitlePart": [ { "place": "Parts:0#SEO", "contentType": [ "Article" ] } ],
                "BodyPart": [ { "place": "Parts:3#settings" } ]
            }
            """, TestContext.Current.CancellationToken);

        try
        {
            using var fileProvider = new PhysicalFileProvider(root);

            // Act
            var names = await GetNamesAsync(CreateFeature(), fileProvider);

            // Assert
            Assert.Equal(["Metadata", "SEO", "Settings"], names.Order(StringComparer.Ordinal));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task GetDescriptorsAsync_NoPlacementFile_ListsNothing()
    {
        var names = await GetNamesAsync(CreateFeature(), new NullFileProvider());

        Assert.Empty(names);
    }

    private static IFeatureInfo CreateFeature()
    {
        var extension = Mock.Of<IExtensionInfo>(extension => extension.Id == "Module" && extension.SubPath == "Module");

        return Mock.Of<IFeatureInfo>(feature => feature.Id == "Module" && feature.Extension == extension);
    }

    /// <summary>
    /// Gets the names of every data localization provider that the module registers, which all list tab and card names.
    /// </summary>
    private static async Task<string[]> GetNamesAsync(IFeatureInfo feature, IFileProvider contentRoot)
    {
        var services = new ServiceCollection();
        new Startup().ConfigureServices(services);
        services.AddSingleton(Mock.Of<IShellFeaturesManager>(manager => manager.GetEnabledFeaturesAsync() == Task.FromResult<IEnumerable<IFeatureInfo>>(new[] { feature })));
        services.AddSingleton(Mock.Of<IHostEnvironment>(environment => environment.ContentRootFileProvider == contentRoot));

        await using var serviceProvider = services.BuildServiceProvider();
        await using var scope = serviceProvider.CreateAsyncScope();

        var descriptors = new List<DataLocalizedString>();
        foreach (var provider in scope.ServiceProvider.GetServices<ILocalizationDataProvider>())
        {
            descriptors.AddRange(await provider.GetDescriptorsAsync());
        }

        Assert.All(descriptors, descriptor => Assert.Equal(TabAndCardNames.DataLocalizationContext, descriptor.Context));

        return descriptors.Select(descriptor => descriptor.Name).ToArray();
    }
}
