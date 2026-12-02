using Microsoft.Extensions.Localization;
using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Shell;
using OrchardCore.Integrations;
using OrchardCore.Integrations.Services;
using OrchardCore.Modules.Manifest;

namespace OrchardCore.Tests.Modules.OrchardCore.Integrations;

public class IntegrationProviderManagerTests
{
    [Fact]
    public void IsIntegrationProvider_FeatureDeclaredWithIntegrationProviderAttribute_ReturnsTrue()
    {
        var (provider, feature) = CreateFeatures();

        Assert.True(provider.IsIntegrationProvider());
        Assert.Equal(["Email"], provider.GetIntegrationProvider().IntegrationTypes);
        Assert.False(feature.IsIntegrationProvider());
    }

    [Fact]
    public async Task GetProvidersAsync_OnlyListsProvidersOfExposedTypes()
    {
        var (smtp, regular) = CreateFeatures();
        var sms = CreateFeature("Test.Sms", new IntegrationProviderAttribute { Id = "Test.Sms", Name = "SMS", IntegrationTypes = ["Sms"] });

        var extensionManager = new Mock<IExtensionManager>();
        extensionManager.Setup(m => m.GetFeatures()).Returns([smtp, regular, sms]);

        var featuresManager = new Mock<IShellFeaturesManager>();
        featuresManager.Setup(m => m.GetAvailableFeaturesAsync()).ReturnsAsync([smtp, regular, sms]);
        featuresManager.Setup(m => m.GetEnabledFeaturesAsync()).ReturnsAsync([smtp]);

        // Only the 'Email' type is exposed by an enabled feature.
        var options = new IntegrationOptions();
        options.AddType("Email", type => type.DisplayName = new LocalizedString("Email", "Email"));

        var manager = new DefaultIntegrationProviderManager(extensionManager.Object, featuresManager.Object, Options.Create(options));

        var provider = Assert.Single(await manager.GetProvidersAsync());

        Assert.Equal("Test.Smtp", provider.Name);
        Assert.Equal("Email", Assert.Single(provider.Types).Name);
        Assert.True(provider.IsEnabled);
        Assert.Null(await manager.FindByNameAsync("Test.Sms"));
    }

    [Fact]
    public async Task GetProvidersAsync_ProviderOfSeveralTypes_IsListedWithItsExposedTypes()
    {
        var both = CreateFeature("Test.Both", new IntegrationProviderAttribute { Id = "Test.Both", Name = "Both", IntegrationTypes = ["Email", "Sms"] });

        var extensionManager = new Mock<IExtensionManager>();
        extensionManager.Setup(m => m.GetFeatures()).Returns([both]);

        var featuresManager = new Mock<IShellFeaturesManager>();
        featuresManager.Setup(m => m.GetAvailableFeaturesAsync()).ReturnsAsync([both]);
        featuresManager.Setup(m => m.GetEnabledFeaturesAsync()).ReturnsAsync([]);

        // Only the 'Sms' type is exposed by an enabled feature: the provider is offered for SMS only.
        var options = new IntegrationOptions();
        options.AddType("Sms", type => type.DisplayName = new LocalizedString("SMS", "SMS"));

        var manager = new DefaultIntegrationProviderManager(extensionManager.Object, featuresManager.Object, Options.Create(options));

        var provider = Assert.Single(await manager.GetProvidersAsync());

        Assert.Equal("Sms", Assert.Single(provider.Types).Name);
        Assert.True(provider.HasType("sms"));
        Assert.False(provider.HasType("Email"));
        Assert.False(provider.IsEnabled);
    }

    private static (IFeatureInfo Provider, IFeatureInfo Feature) CreateFeatures()
    {
        var provider = CreateFeature("Test.Smtp", new IntegrationProviderAttribute { Id = "Test.Smtp", Name = "SMTP", IntegrationTypes = ["Email"] });
        var feature = CreateFeature("Test.Feature", new FeatureAttribute { Id = "Test.Feature", Name = "Feature" });

        return (provider, feature);
    }

    internal static FeatureInfo CreateFeature(string id, FeatureAttribute declaration)
    {
        var module = new ModuleAttribute();
        module.Features.Add(declaration);

        var manifest = new Mock<IManifestInfo>();
        manifest.SetupGet(m => m.ModuleInfo).Returns(module);

        var extension = new Mock<IExtensionInfo>();
        extension.SetupGet(e => e.Manifest).Returns(manifest.Object);
        extension.SetupGet(e => e.Id).Returns(id);

        return new FeatureInfo(id, declaration.Name, 0, "Communication", "", extension.Object, [], false, false, false);
    }
}
