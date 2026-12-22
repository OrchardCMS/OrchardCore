using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Builders;
using OrchardCore.Environment.Shell.Configuration;
using OrchardCore.Environment.Shell.Descriptor;
using OrchardCore.Environment.Shell.Descriptor.Models;
using OrchardCore.Environment.Shell.Descriptor.Settings;
using OrchardCore.Environment.Shell.Scope;

namespace OrchardCore.Tests.Shell;

public class FeaturesEnabledWithDependenciesTests
{
    // Integrations and Email are regular features, the editor of SMTP is enabled with both of them, the SMTP provider
    // depends on its editor, and a chained feature is enabled with the editor.
    private static readonly IFeatureInfo[] s_features =
    [
        Feature("Integrations"),
        Feature("Settings"),
        Feature("Email", dependencies: ["Settings"]),
        Feature("Sms"),
        Feature("Smtp.UI", enabledWithDependencies: true, dependencies: ["Integrations", "Email"]),
        Feature("Smtp", dependencies: ["Smtp.UI"]),
        Feature("Smtp.UI.Extra", enabledWithDependencies: true, dependencies: ["Smtp.UI"]),
        Feature("Twilio.UI", enabledWithDependencies: true, dependencies: ["Integrations", "Sms"]),
    ];

    [Fact]
    public void GetFeaturesEnabledWithDependencies_AllDependenciesEnabled_ResolvesChains()
    {
        var extensionManager = new FakeExtensionManager(s_features);

        var features = extensionManager.GetFeaturesEnabledWithDependencies(["Integrations", "Settings", "Email"]);

        Assert.Equal(["Smtp.UI", "Smtp.UI.Extra"], features.Order());
    }

    [Fact]
    public void GetFeaturesEnabledWithDependencies_MissingDependency_ReturnsNothing()
    {
        var extensionManager = new FakeExtensionManager(s_features);

        Assert.Empty(extensionManager.GetFeaturesEnabledWithDependencies(["Integrations"]));
        Assert.Empty(extensionManager.GetFeaturesEnabledWithDependencies(["Email", "Settings"]));
    }

    [Fact]
    public void GetFeaturesEnabledWithDependencies_AlreadyEnabled_IsNotReturnedAgain()
    {
        var extensionManager = new FakeExtensionManager(s_features);

        var features = extensionManager.GetFeaturesEnabledWithDependencies(["Integrations", "Settings", "Email", "Smtp.UI"]);

        Assert.Equal(["Smtp.UI.Extra"], features);
    }

    [Fact]
    public async Task ConfiguredFeaturesShellDescriptorManager_AddsTheFeaturesEnabledWithTheirDependencies()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>
            {
                ["Features:0"] = "Integrations",
                ["Features:1"] = "Email",
            })
            .Build();

        var manager = new ConfiguredFeaturesShellDescriptorManager(
            new ShellConfiguration(configuration),
            [],
            new FakeExtensionManager(s_features));

        var descriptor = await manager.GetShellDescriptorAsync();

        Assert.Equal(
            ["Email", "Integrations", "Settings", "Smtp.UI", "Smtp.UI.Extra"],
            descriptor.Features.Select(feature => feature.Id).Order());
    }

    [Fact]
    public async Task UpdateFeaturesAsync_EnablingADependency_EnablesTheFeatureWithoutStoringIt()
    {
        var extensionManager = new FakeExtensionManager(s_features);
        var descriptorManager = new RecordingShellDescriptorManager();
        var descriptor = Descriptor("Integrations");

        await InShellScopeAsync(async () =>
        {
            var manager = CreateFeaturesManager(extensionManager, descriptorManager);

            var (disabled, enabled) = await manager.UpdateFeaturesAsync(descriptor, [], [Find("Email")], force: true);

            Assert.Empty(disabled);
            Assert.Contains(enabled, feature => feature.Id == "Smtp.UI");
            Assert.Contains(enabled, feature => feature.Id == "Smtp.UI.Extra");
        });

        Assert.Equal(["Email", "Integrations", "Settings"], descriptorManager.StoredFeatureIds.Order());
    }

    [Fact]
    public async Task UpdateFeaturesAsync_DisablingADependency_DisablesTheFeature()
    {
        var extensionManager = new FakeExtensionManager(s_features);
        var descriptorManager = new RecordingShellDescriptorManager();
        var descriptor = Descriptor("Integrations", "Settings", "Email", "Smtp.UI", "Smtp.UI.Extra");

        await InShellScopeAsync(async () =>
        {
            var manager = CreateFeaturesManager(extensionManager, descriptorManager);

            var (disabled, enabled) = await manager.UpdateFeaturesAsync(descriptor, [Find("Integrations")], [], force: true);

            Assert.Empty(enabled);
            Assert.Equal(["Integrations", "Smtp.UI", "Smtp.UI.Extra"], disabled.Select(feature => feature.Id).Order());
        });

        Assert.Equal(["Email", "Settings"], descriptorManager.StoredFeatureIds.Order());
    }

    [Fact]
    public async Task UpdateFeaturesAsync_DisablingADependencyWithoutForce_IsNotBlockedByTheFeature()
    {
        var extensionManager = new FakeExtensionManager(s_features);
        var descriptorManager = new RecordingShellDescriptorManager();
        var descriptor = Descriptor("Integrations", "Settings", "Email", "Smtp.UI", "Smtp.UI.Extra");

        await InShellScopeAsync(async () =>
        {
            var manager = CreateFeaturesManager(extensionManager, descriptorManager);

            var (disabled, enabled) = await manager.UpdateFeaturesAsync(descriptor, [Find("Integrations")], [], force: false);

            Assert.Empty(enabled);
            Assert.Equal(["Integrations", "Smtp.UI", "Smtp.UI.Extra"], disabled.Select(feature => feature.Id).Order());
        });

        Assert.Equal(["Email", "Settings"], descriptorManager.StoredFeatureIds.Order());
    }

    [Fact]
    public async Task UpdateFeaturesAsync_DisablingADependencyWithoutForce_IsBlockedByARegularDependent()
    {
        var extensionManager = new FakeExtensionManager(s_features);
        var descriptorManager = new RecordingShellDescriptorManager();
        var descriptor = Descriptor("Integrations", "Settings", "Email", "Smtp", "Smtp.UI", "Smtp.UI.Extra");

        await InShellScopeAsync(async () =>
        {
            var manager = CreateFeaturesManager(extensionManager, descriptorManager);

            var (disabled, enabled) = await manager.UpdateFeaturesAsync(descriptor, [Find("Email")], [], force: false);

            Assert.Empty(enabled);
            Assert.Empty(disabled);
        });

        Assert.Null(descriptorManager.StoredFeatureIds);
    }

    [Fact]
    public async Task UpdateFeaturesAsync_DisablingTheFeatureByHand_IsIgnored()
    {
        var extensionManager = new FakeExtensionManager(s_features);
        var descriptorManager = new RecordingShellDescriptorManager();
        var descriptor = Descriptor("Integrations", "Settings", "Email", "Smtp.UI", "Smtp.UI.Extra");

        await InShellScopeAsync(async () =>
        {
            var manager = CreateFeaturesManager(extensionManager, descriptorManager);

            var (disabled, enabled) = await manager.UpdateFeaturesAsync(descriptor, [Find("Smtp.UI")], [], force: true);

            Assert.Empty(disabled);
            Assert.Empty(enabled);
        });

        Assert.Null(descriptorManager.StoredFeatureIds);
    }

    [Fact]
    public async Task UpdateFeaturesAsync_EnablingAFeatureDependingOnIt_EnablesItsDependencies()
    {
        var extensionManager = new FakeExtensionManager(s_features);
        var descriptorManager = new RecordingShellDescriptorManager();
        var descriptor = Descriptor();

        await InShellScopeAsync(async () =>
        {
            var manager = CreateFeaturesManager(extensionManager, descriptorManager);

            var (_, enabled) = await manager.UpdateFeaturesAsync(descriptor, [], [Find("Smtp")], force: true);

            Assert.Equal(
                ["Email", "Integrations", "Settings", "Smtp", "Smtp.UI", "Smtp.UI.Extra"],
                enabled.Select(feature => feature.Id).Order());
        });

        // The feature is enabled because its dependencies are, so it isn't stored.
        Assert.Equal(["Email", "Integrations", "Settings", "Smtp"], descriptorManager.StoredFeatureIds.Order());
    }

    private static IFeatureInfo Find(string id)
        => s_features.Single(feature => feature.Id == id);

    private static ShellDescriptor Descriptor(params string[] featureIds)
        => new()
        {
            SerialNumber = 1,
            Features = featureIds.Select(id => new ShellFeature(id)).ToList(),
            Installed = featureIds.Select(id => new InstalledShellFeature(new ShellFeature(id))).ToList(),
        };

    private static ShellDescriptorFeaturesManager CreateFeaturesManager(IExtensionManager extensionManager, IShellDescriptorManager descriptorManager)
        => new(extensionManager, [], descriptorManager, NullLogger<ShellFeaturesManager>.Instance);

    // The features manager raises the feature events with the services of the current shell scope.
    private static async Task InShellScopeAsync(Func<Task> execute)
    {
        var shellContext = new ShellContext
        {
            Settings = new ShellSettings(),
            ServiceProvider = new ServiceCollection().BuildServiceProvider(),
        };

        var scope = new ShellScope(shellContext);
        scope.StartAsyncFlow();

        await execute();
    }

    private static FeatureInfo Feature(string id, bool enabledWithDependencies = false, string[] dependencies = null)
        => new(id, id, 0, "Tests", "", new ExtensionInfo(id), dependencies ?? [], [], [], false, false, false, enabledWithDependencies);

    private sealed class RecordingShellDescriptorManager : IShellDescriptorManager
    {
        public string[] StoredFeatureIds { get; private set; }

        public Task<ShellDescriptor> GetShellDescriptorAsync()
            => throw new NotSupportedException();

        public Task UpdateShellDescriptorAsync(int priorSerialNumber, IEnumerable<ShellFeature> enabledFeatures)
        {
            StoredFeatureIds = enabledFeatures.Select(feature => feature.Id).ToArray();

            return Task.CompletedTask;
        }
    }

    private sealed class FakeExtensionManager : IExtensionManager
    {
        private readonly IFeatureInfo[] _features;

        public FakeExtensionManager(IFeatureInfo[] features)
        {
            _features = features;
        }

        public IEnumerable<IFeatureInfo> GetFeatures()
            => _features;

        public IEnumerable<IFeatureInfo> GetFeatures(string[] featureIdsToLoad)
            => _features.Where(feature => featureIdsToLoad.Contains(feature.Id));

        // The dependencies of a feature, itself included, dependencies first.
        public IEnumerable<IFeatureInfo> GetFeatureDependencies(string featureId)
        {
            var result = new List<IFeatureInfo>();

            void Visit(string id)
            {
                var feature = _features.Single(feature => feature.Id == id);

                foreach (var dependency in feature.Dependencies)
                {
                    Visit(dependency);
                }

                if (!result.Contains(feature))
                {
                    result.Add(feature);
                }
            }

            Visit(featureId);

            return result;
        }

        // The features depending on a feature, itself included, the feature first.
        public IEnumerable<IFeatureInfo> GetDependentFeatures(string featureId)
            => _features.Where(feature => GetFeatureDependencies(feature.Id).Any(dependency => dependency.Id == featureId));

        public Task<IEnumerable<IFeatureInfo>> LoadFeaturesAsync(string[] featureIdsToLoad)
            => Task.FromResult<IEnumerable<IFeatureInfo>>(featureIdsToLoad
                .Where(id => _features.Any(feature => feature.Id == id))
                .SelectMany(GetFeatureDependencies)
                .Distinct()
                .ToArray());

        public Task<IEnumerable<IFeatureInfo>> LoadFeaturesAsync(IEnumerable<string> featureIdsToLoad)
            => LoadFeaturesAsync(featureIdsToLoad.ToArray());

        public IExtensionInfo GetExtension(string extensionId)
            => throw new NotSupportedException();

        public IEnumerable<IExtensionInfo> GetExtensions()
            => [];

        public Task<ExtensionEntry> LoadExtensionAsync(IExtensionInfo extensionInfo)
            => throw new NotSupportedException();

        public Task<IEnumerable<IFeatureInfo>> LoadFeaturesAsync()
            => Task.FromResult<IEnumerable<IFeatureInfo>>(_features);
    }
}
