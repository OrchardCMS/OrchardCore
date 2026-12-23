using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Descriptors.ShapeTemplateStrategy;
using OrchardCore.DisplayManagement.Extensions;
using OrchardCore.DisplayManagement.Implementation;
using OrchardCore.DisplayManagement.Manifest;
using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Extensions.Manifests;
using OrchardCore.Environment.Shell;
using OrchardCore.Locking;
using OrchardCore.Modules.Manifest;
using OrchardCore.Tests.Stubs;

namespace OrchardCore.Tests.DisplayManagement.Descriptors;

public class DefaultShapeTableManagerTests : IDisposable
{
    private readonly IServiceProvider _serviceProvider;

    private sealed class TestModuleExtensionInfo : IExtensionInfo
    {
        public TestModuleExtensionInfo(string name)
        {
            var dic1 = new Dictionary<string, string>()
            {
                {"name", name},
                {"description", name},
                {"type", "module"},
            };

            var memConfigSrc1 = new MemoryConfigurationSource { InitialData = dic1 };
            var configurationBuilder = new ConfigurationBuilder();
            configurationBuilder.Add(memConfigSrc1);

            Manifest = new ManifestInfo(new ModuleAttribute());

            var features =
                new List<IFeatureInfo>()
                {
                    { new FeatureInfo(name, name, 0, string.Empty, string.Empty, this, [], false, false, false) },
                };

            Features = features;
        }

        public IFileInfo ExtensionFileInfo { get; set; }
        public IEnumerable<IFeatureInfo> Features { get; set; }
        public string Id { get; set; }
        public IManifestInfo Manifest { get; set; }
        public string SubPath { get; set; }
        public bool Exists => true;
    }

    private sealed class TestThemeExtensionInfo : IThemeExtensionInfo
    {
        public TestThemeExtensionInfo(string name)
        {
            var dic1 = new Dictionary<string, string>()
            {
                {"name", name},
                {"description", name},
                {"type", "theme"},
            };

            var memConfigSrc1 = new MemoryConfigurationSource { InitialData = dic1 };
            var configurationBuilder = new ConfigurationBuilder();
            configurationBuilder.Add(memConfigSrc1);

            Manifest = new ManifestInfo(new ThemeAttribute());

            var features =
                new List<IFeatureInfo>()
                {
                    { new FeatureInfo(name, name, 0, string.Empty, string.Empty, this, [], false, false, false) },
                };

            Features = features;

            Id = name;
        }

        public TestThemeExtensionInfo(string name, IFeatureInfo baseTheme)
        {
            var dic1 = new Dictionary<string, string>()
            {
                {"name", name},
                {"description", name},
                {"type", "theme"},
                {"basetheme", baseTheme.Id },
            };

            var memConfigSrc1 = new MemoryConfigurationSource { InitialData = dic1 };
            var configurationBuilder = new ConfigurationBuilder();
            configurationBuilder.Add(memConfigSrc1);

            Manifest = new ManifestInfo(new ThemeAttribute());

            Features =
                new List<IFeatureInfo>()
                {
                    { new FeatureInfo(name, name, 0, string.Empty, string.Empty, this, [baseTheme.Id], false, false, false) },
                };

            Id = name;
        }

        public IFileInfo ExtensionFileInfo { get; set; }
        public IEnumerable<IFeatureInfo> Features { get; set; }
        public string Id { get; set; }
        public IManifestInfo Manifest { get; set; }
        public string SubPath { get; set; }
        public bool Exists => true;
    }

    public DefaultShapeTableManagerTests()
    {
        IServiceCollection serviceCollection = new ServiceCollection();

        serviceCollection.AddLogging();
        serviceCollection.AddMemoryCache();
        serviceCollection.AddScoped<IShellFeaturesManager, TestShellFeaturesManager>();
        serviceCollection.AddScoped<IShapeTableManager, DefaultShapeTableManager>();
        serviceCollection.AddKeyedSingleton<IDictionary<string, Task<ShapeTable>>>(nameof(DefaultShapeTableManager), new ConcurrentDictionary<string, Task<ShapeTable>>());
        serviceCollection.AddSingleton<ILocalLock, LocalLock>();
        serviceCollection.AddSingleton<ITypeFeatureProvider, TypeFeatureProvider>();
        serviceCollection.AddSingleton<IHostEnvironment>(new StubHostingEnvironment());

        var testFeatureExtensionInfo = new TestModuleExtensionInfo("Testing");
        var theme1FeatureExtensionInfo = new TestThemeExtensionInfo("Theme1");
        var baseThemeFeatureExtensionInfo = new TestThemeExtensionInfo("BaseTheme");
        var derivedThemeFeatureExtensionInfo = new TestThemeExtensionInfo("DerivedTheme", baseThemeFeatureExtensionInfo.Features.First());

        var features = new[] {
            testFeatureExtensionInfo.Features.First(),
            theme1FeatureExtensionInfo.Features.First(),
            baseThemeFeatureExtensionInfo.Features.First(),
            derivedThemeFeatureExtensionInfo.Features.First(),
        };

        serviceCollection.AddSingleton<IExtensionManager>(new TestExtensionManager(features));

#pragma warning disable CA1861 // Avoid constant arrays as arguments
        TestShapeProvider.InitFeatureShapes(new Dictionary<IFeatureInfo, IEnumerable<string>>
        {
            { TestFeature(), new[] {"Hello"} },
            { features[1], new[] {"Theme1Shape"} },
            { features[2], new[] {"DerivedShape", "OverriddenShape"} },
            { features[3], new[] {"BaseShape", "OverriddenShape"} },
        });
#pragma warning restore CA1861 // Avoid constant arrays as arguments

        serviceCollection.AddShapeTableProvider<TestShapeProvider>();
        serviceCollection.AddScoped(sp => (TestShapeProvider)sp.GetService<IShapeTableProvider>());

        _serviceProvider = serviceCollection.BuildServiceProvider();

        var typeFeatureProvider = _serviceProvider.GetService<ITypeFeatureProvider>();
        typeFeatureProvider.TryAdd(typeof(TestShapeProvider), TestFeature());
    }

    private static FeatureInfo TestFeature()
    {
        return new FeatureInfo("Testing", new TestModuleExtensionInfo("Testing"));
    }

    public class TestShellFeaturesManager : IShellFeaturesManager
    {
        private readonly IExtensionManager _extensionManager;

        public TestShellFeaturesManager(IExtensionManager extensionManager)
        {
            _extensionManager = extensionManager;
        }

        public Task<IEnumerable<IFeatureInfo>> GetEnabledFeaturesAsync()
        {
            return Task.FromResult(_extensionManager.GetFeatures());
        }

        public Task<IEnumerable<IFeatureInfo>> GetAlwaysEnabledFeaturesAsync()
        {
            throw new NotImplementedException();
        }

        public Task<IEnumerable<IFeatureInfo>> GetDisabledFeaturesAsync()
        {
            throw new NotImplementedException();
        }

        public Task<(IEnumerable<IFeatureInfo>, IEnumerable<IFeatureInfo>)> UpdateFeaturesAsync(IEnumerable<IFeatureInfo> featuresToDisable, IEnumerable<IFeatureInfo> featuresToEnable, bool force)
        {
            throw new NotImplementedException();
        }

        public Task<IEnumerable<IExtensionInfo>> GetEnabledExtensionsAsync()
        {
            return Task.FromResult(_extensionManager.GetExtensions());
        }

        public Task<IEnumerable<IFeatureInfo>> GetAvailableFeaturesAsync()
        {
            return Task.FromResult(_extensionManager.GetFeatures());
        }

        public Task<IEnumerable<IExtensionInfo>> GetAvailableExtensionsAsync()
        {
            return Task.FromResult(_extensionManager.GetExtensions());
        }
    }

    public class TestExtensionManager : IExtensionManager
    {
        private readonly IEnumerable<IFeatureInfo> _features;
        public TestExtensionManager(IEnumerable<IFeatureInfo> features)
        {
            _features = features;
        }

        public IEnumerable<IFeatureInfo> GetFeatureDependencies(string featureId)
        {
            var feature = _features.First(x => x.Id == featureId);

            return _features.Where(x => feature.Dependencies.Contains(x.Id));
        }

        public IExtensionInfo GetExtension(string extensionId)
        {
            return _features.Select(x => x.Extension).First(x => x.Id == extensionId);
        }

        public IEnumerable<IExtensionInfo> GetExtensions()
        {
            return _features.Select(x => x.Extension).Distinct();
        }

        public Task<ExtensionEntry> LoadExtensionAsync(IExtensionInfo extensionInfo)
        {
            throw new NotImplementedException();
        }

        public Task<IEnumerable<ExtensionEntry>> LoadExtensionsAsync(IEnumerable<IExtensionInfo> extensionInfos)
        {
            throw new NotImplementedException();
        }

#pragma warning disable CA1822 // Mark members as static
        public Task<IFeatureInfo> LoadFeatureAsync(IFeatureInfo feature)
        {
            return Task.FromResult(feature);
        }

        public Task<IEnumerable<IFeatureInfo>> LoadFeaturesAsync(IEnumerable<IFeatureInfo> features)
        {
            return Task.FromResult(features);
        }
#pragma warning restore CA1822 // Mark members as static

        public IEnumerable<IFeatureInfo> GetFeatures()
        {
            return _features;
        }

        public IEnumerable<IFeatureInfo> GetFeatures(string[] featureIdsToLoad)
            => GetFeatures((IEnumerable<string>)featureIdsToLoad);

        public IEnumerable<IFeatureInfo> GetFeatures(IEnumerable<string> featureIdsToLoad)
        {
            return _features.Where(x => featureIdsToLoad.Contains(x.Id));
        }

        public IEnumerable<IFeatureInfo> GetDependentFeatures(string featureId)
        {
            throw new NotImplementedException();
        }

        public Task<IEnumerable<IFeatureInfo>> LoadFeaturesAsync()
        {
            throw new NotImplementedException();
        }

        public Task<IEnumerable<IFeatureInfo>> LoadFeaturesAsync(string[] featureIdsToLoad)
            => LoadFeaturesAsync((IEnumerable<string>)featureIdsToLoad);

        public Task<IEnumerable<IFeatureInfo>> LoadFeaturesAsync(IEnumerable<string> featureIdsToLoad)
        {
            throw new NotImplementedException();
        }
    }

    public class TestShapeProvider : IShapeTableProvider
    {
        private static IDictionary<IFeatureInfo, IEnumerable<string>> s_featureShapes;

        public static IDictionary<IFeatureInfo, IEnumerable<string>> FeatureShapes => s_featureShapes;

        public Action<ShapeTableBuilder> Discover = x => { };

        public static void InitFeatureShapes(IDictionary<IFeatureInfo, IEnumerable<string>> featureShapes)
            => s_featureShapes = featureShapes;

        ValueTask IShapeTableProvider.DiscoverAsync(ShapeTableBuilder builder)
        {
            foreach (var pair in FeatureShapes)
            {
                foreach (var shape in pair.Value)
                {
                    builder.Describe(shape).From(pair.Key).BoundAs(pair.Key.Id, null);
                }
            }

            Discover(builder);

            return ValueTask.CompletedTask;
        }
    }

    [Fact]
    public void ManagerCanBeResolved_Default_Succeeds()
    {
        var manager = _serviceProvider.GetService<IShapeTableManager>();
        Assert.NotNull(manager);
    }

    [Fact]
    public async Task DefaultShapeTableIsReturnedForNullOrEmpty_Default_Succeeds()
    {
        var manager = _serviceProvider.GetService<IShapeTableManager>();
        var shapeTable1 = await manager.GetShapeTableAsync(null);
        var shapeTable2 = await manager.GetShapeTableAsync(string.Empty);
        Assert.NotNull(shapeTable1.Descriptors["Hello"]);
        Assert.NotNull(shapeTable2.Descriptors["Hello"]);
    }

    [Fact]
    public async Task CallbackAlterationsContributeToDescriptor_Default_Succeeds()
    {
        Func<ShapeDisplayContext, ValueTask> displaying = _ => ValueTask.CompletedTask;

        _serviceProvider.GetService<TestShapeProvider>().Discover =
            builder => builder.Describe("Foo").From(TestFeature())
                .OnDisplaying(displaying)
                .Wrapper("FooWrapper");

        var manager = _serviceProvider.GetService<IShapeTableManager>();

        var foo = (await manager.GetShapeTableAsync(null)).Descriptors["Foo"];

        Assert.Same(displaying, foo.Displaying.Single());
        Assert.Equal(["FooWrapper"], foo.Wrappers);
    }

    [Fact]
    public async Task DefaultPlacementIsReturnedByDefault_Default_Succeeds()
    {
        var shapeType = nameof(DefaultPlacementIsReturnedByDefault_Default_Succeeds);

        _serviceProvider.GetService<TestShapeProvider>().Discover =
            builder => builder.Describe(shapeType).From(TestFeature());

        var manager = _serviceProvider.GetService<IShapeTableManager>();

        var hello = (await manager.GetShapeTableAsync(null)).Descriptors[shapeType];
        hello.DefaultPlacement = "Header:5";
        var result = hello.Placement(null);
        Assert.Equal("Header:5", result.Location);
    }

    [Fact]
    public async Task DescribedPlacementIsReturnedIfNotNull_Default_Succeeds()
    {
        var shapeDetail = new ShapePlacementContext("Foo", "Detail", string.Empty, null);
        var shapeSummary = new ShapePlacementContext("Foo", "Summary", string.Empty, null);
        var shapeTitle = new ShapePlacementContext("Foo", "Title", string.Empty, null);

        _serviceProvider.GetService<TestShapeProvider>().Discover =
            builder => builder.Describe("Hello1").From(TestFeature())
                .Placement(ctx => ctx.DisplayType == "Detail" ? new PlacementInfo("Main") : null)
                .Placement(ctx => ctx.DisplayType == "Summary" ? new PlacementInfo(string.Empty) : null);

        var manager = _serviceProvider.GetService<IShapeTableManager>();
        var hello = (await manager.GetShapeTableAsync(null)).Descriptors["Hello1"];
        var result1 = hello.Placement(shapeDetail);
        var result2 = hello.Placement(shapeSummary);
        var result3 = hello.Placement(shapeTitle);
        hello.DefaultPlacement = "Header:5";
        var result4 = hello.Placement(shapeDetail);
        var result5 = hello.Placement(shapeSummary);
        var result6 = hello.Placement(shapeTitle);

        Assert.Equal("Main", result1.Location);
        Assert.Empty(result2.Location);
        Assert.Null(result3);
        Assert.Equal("Main", result4.Location);
        Assert.Empty(result5.Location);
        Assert.Equal("Header:5", result6.Location);
    }

    [Fact]
    public async Task TwoArgumentVariationDoesSameThing_Default_Succeeds()
    {
        var shapeDetail = new ShapePlacementContext("Foo", "Detail", string.Empty, null);
        var shapeSummary = new ShapePlacementContext("Foo", "Summary", string.Empty, null);
        var shapeTitle = new ShapePlacementContext("Foo", "Title", string.Empty, null);

        _serviceProvider.GetService<TestShapeProvider>().Discover =
            builder => builder.Describe("Hello2").From(TestFeature())
                .Placement(ctx => ctx.DisplayType == "Detail", new PlacementInfo("Main"))
                .Placement(ctx => ctx.DisplayType == "Summary", new PlacementInfo(string.Empty));

        var manager = _serviceProvider.GetService<IShapeTableManager>();
        var hello = (await manager.GetShapeTableAsync(null)).Descriptors["Hello2"];
        var result1 = hello.Placement(shapeDetail);
        var result2 = hello.Placement(shapeSummary);
        var result3 = hello.Placement(shapeTitle);
        hello.DefaultPlacement = "Header:5";
        var result4 = hello.Placement(shapeDetail);
        var result5 = hello.Placement(shapeSummary);
        var result6 = hello.Placement(shapeTitle);

        Assert.Equal("Main", result1.Location);
        Assert.Empty(result2.Location);
        Assert.Null(result3);
        Assert.Equal("Main", result4.Location);
        Assert.Empty(result5.Location);
        Assert.Equal("Header:5", result6.Location);
    }

    // "Path not supported yet"
    [Fact]
    internal async Task PathConstraint_Default_Match()
    {
        // all path have a trailing / as per the current implementation
        // todo: (sebros) find a way to 'use' the current implementation in DefaultContentDisplay.BindPlacement instead of emulating it

        var rules = new[] {
            Tuple.Create("~/my-blog", "~/my-blog/", true),
            Tuple.Create("~/my-blog/", "~/my-blog/", true),

            // star match
            Tuple.Create("~/my-blog*", "~/my-blog/", true),
            Tuple.Create("~/my-blog*", "~/my-blog/my-post/", true),
            Tuple.Create("~/my-blog/*", "~/my-blog/", true),
            Tuple.Create("~/my-blog/*", "~/my-blog123/", false),
            Tuple.Create("~/my-blog*", "~/my-blog123/", true),
        };

        foreach (var rule in rules)
        {
            var path = rule.Item1;
            var context = rule.Item2;
            var match = rule.Item3;
            var shapeType = nameof(PathConstraint_Default_Match);

            _serviceProvider.GetService<TestShapeProvider>().Discover =
                builder => builder.Describe(shapeType).From(TestFeature())
                               .Placement(ctx => true, new PlacementInfo("Match"));

            var manager = _serviceProvider.GetService<IShapeTableManager>();
            var hello = (await manager.GetShapeTableAsync(null)).Descriptors[shapeType];
            //var result = hello.Placement(new ShapePlacementContext { Path = context });

            //if (match)
            //{
            //    Assert.Equal("Match", result.Location);
            //}
            //else
            //{
            //    Assert.Null(result.Location);
            //}
        }
    }

    [Fact]
    public async Task OnlyShapesFromTheGivenThemeAreProvided_Default_Succeeds()
    {
        _serviceProvider.GetService<TestShapeProvider>();
        var manager = _serviceProvider.GetService<IShapeTableManager>();
        var table = await manager.GetShapeTableAsync("Theme1");
        Assert.True(table.Descriptors.ContainsKey("Theme1Shape"));
        Assert.False(table.Descriptors.ContainsKey("DerivedShape"));
        Assert.False(table.Descriptors.ContainsKey("BaseShape"));
    }

    [Fact]
    public async Task ShapesFromTheBaseThemeAreProvided_Default_Succeeds()
    {
        _serviceProvider.GetService<TestShapeProvider>();
        var manager = _serviceProvider.GetService<IShapeTableManager>();
        var table = await manager.GetShapeTableAsync("DerivedTheme");
        Assert.False(table.Descriptors.ContainsKey("Theme1Shape"));
        Assert.True(table.Descriptors.ContainsKey("DerivedShape"));
        Assert.True(table.Descriptors.ContainsKey("BaseShape"));
    }

    [Fact]
    public async Task DerivedThemesCanOverrideBaseThemeShapeBindings_Default_Succeeds()
    {
        _serviceProvider.GetService<TestShapeProvider>();
        var manager = _serviceProvider.GetService<IShapeTableManager>();
        var table = await manager.GetShapeTableAsync("DerivedTheme");
        Assert.True(table.Bindings.TryGetValue("OverriddenShape", out _));
        Assert.Equal("DerivedTheme", table.Descriptors["OverriddenShape"].BindingSource);
    }

    /// <summary>
    /// Tests that when an IShapeTableProvider is registered for multiple features using ITypeFeatureProvider,
    /// the DefaultShapeTableManager processes the provider separately for each feature it belongs to.
    /// This ensures that shapes from all features are properly discovered and registered.
    /// Related to PR: https://github.com/OrchardCMS/OrchardCore/pull/18502
    /// </summary>
    [Fact]
    public async Task ShapeTableProviderRegisteredInMultipleFeaturesIsProcessedForEachFeature_Default_Succeeds()
    {
        // Arrange
        IServiceCollection serviceCollection = new ServiceCollection();

        serviceCollection.AddLogging();
        serviceCollection.AddMemoryCache();
        serviceCollection.AddScoped<IShellFeaturesManager, TestShellFeaturesManager>();
        serviceCollection.AddScoped<IShapeTableManager, DefaultShapeTableManager>();
        serviceCollection.AddKeyedSingleton<IDictionary<string, Task<ShapeTable>>>(nameof(DefaultShapeTableManager), new ConcurrentDictionary<string, Task<ShapeTable>>());
        serviceCollection.AddSingleton<ILocalLock, LocalLock>();
        serviceCollection.AddSingleton<ITypeFeatureProvider, TypeFeatureProvider>();
        serviceCollection.AddSingleton<IHostEnvironment>(new StubHostingEnvironment());

        // Create two separate features
        var feature1Info = new TestModuleExtensionInfo("Feature1");
        var feature2Info = new TestModuleExtensionInfo("Feature2");

        var feature1 = feature1Info.Features.First();
        var feature2 = feature2Info.Features.First();

        var features = new[] { feature1, feature2 };

        serviceCollection.AddSingleton<IExtensionManager>(new TestExtensionManager(features));

        // Create a shape provider that tracks which features it was called for
        var calledForFeatures = new List<IFeatureInfo>();
        var multiFeatureProvider = new TestMultiFeatureShapeProvider(calledForFeatures);

        serviceCollection.AddSingleton<IShapeTableProvider>(multiFeatureProvider);

        var serviceProvider = serviceCollection.BuildServiceProvider();

        // Register the provider for both features
        var typeFeatureProvider = serviceProvider.GetService<ITypeFeatureProvider>();
        typeFeatureProvider.TryAdd(typeof(TestMultiFeatureShapeProvider), feature1);
        typeFeatureProvider.TryAdd(typeof(TestMultiFeatureShapeProvider), feature2);

        // Act
        var manager = serviceProvider.GetService<IShapeTableManager>();
        var shapeTable = await manager.GetShapeTableAsync(null);

        // Assert
        // The provider should have been called once for each feature it's registered to
        Assert.Equal(2, calledForFeatures.Count);
        Assert.Contains(feature1, calledForFeatures);
        Assert.Contains(feature2, calledForFeatures);

        // Both features should have contributed their shapes
        Assert.True(shapeTable.Descriptors.ContainsKey("Feature1Shape"));
        Assert.True(shapeTable.Descriptors.ContainsKey("Feature2Shape"));

        (serviceProvider as IDisposable)?.Dispose();
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task GetShapeTable_FeaturesEnabledAcrossTenants_PreservesTemplateBindings(bool secondFeatureFirst, bool providerOnlyTenantFirst)
    {
        // Unique feature IDs isolate each case from the process-wide descriptor cache.
        var moduleId = $"MultiFeatureModule-{Guid.NewGuid():N}";
        var module = new TestModuleExtensionInfo(moduleId) { Id = moduleId, SubPath = moduleId };
        var firstFeature = new FeatureInfo($"{moduleId}.First", module);
        var secondFeature = new FeatureInfo($"{moduleId}.Second", module);
        module.Features = [firstFeature, secondFeature];

        var infrastructure = new TestModuleExtensionInfo($"{moduleId}.Infrastructure")
        {
            Id = $"{moduleId}.Infrastructure",
            SubPath = $"{moduleId}.Infrastructure",
        };
        var infrastructureFeature = infrastructure.Features.Single();
        var extensionManager = new TestExtensionManager([infrastructureFeature, firstFeature, secondFeature]);

        IFileInfo[] templateFiles = [Mock.Of<IFileInfo>(file => file.Name == "SharedTemplate.cshtml")];
        var directoryContents = new Mock<IDirectoryContents>();
        directoryContents.SetupGet(contents => contents.Exists).Returns(true);
        directoryContents.Setup(contents => contents.GetEnumerator()).Returns(() => templateFiles.AsEnumerable().GetEnumerator());

        var fileProvider = new Mock<IFileProvider>();
        fileProvider.Setup(provider => provider.GetDirectoryContents(It.IsAny<string>())).Returns(NotFoundDirectoryContents.Singleton);
        fileProvider.Setup(provider => provider.GetDirectoryContents($"{module.SubPath}/Views")).Returns(directoryContents.Object);
        var fileProviderAccessor = Mock.Of<IShapeTemplateFileProviderAccessor>(accessor => accessor.FileProvider == fileProvider.Object);
        var viewEngine = Mock.Of<IShapeTemplateViewEngine>(engine => engine.TemplateFileExtensions == new[] { ".cshtml" });

        if (providerOnlyTenantFirst)
        {
            var providerOnlyTable = await BuildTenantShapeTableAsync([secondFeature], includeTemplateBindings: false);
            Assert.Contains($"{secondFeature.Id}Shape", providerOnlyTable.Descriptors.Keys);
            Assert.DoesNotContain("SharedTemplate", providerOnlyTable.Bindings.Keys);
        }

        IFeatureInfo[][] tenantFeatures = secondFeatureFirst
            ? [[secondFeature], [firstFeature], [firstFeature, secondFeature]]
            : [[firstFeature], [firstFeature, secondFeature], [secondFeature]];

        var cachedTemplateFeatures = new HashSet<IFeatureInfo>();
        var templateDiscoveries = 0;

        foreach (var enabledFeatures in tenantFeatures)
        {
            var table = await BuildTenantShapeTableAsync(enabledFeatures);

            if (enabledFeatures.Any(feature => !cachedTemplateFeatures.Contains(feature)))
            {
                templateDiscoveries++;
            }

            cachedTemplateFeatures.UnionWith(enabledFeatures);
            fileProvider.Verify(provider => provider.GetDirectoryContents($"{module.SubPath}/Views"), Times.Exactly(templateDiscoveries));

            if (enabledFeatures.Contains(secondFeature))
            {
                Assert.Contains($"{secondFeature.Id}Shape", table.Descriptors.Keys);
            }

            Assert.True(table.Bindings.TryGetValue("SharedTemplate", out var binding),
                $"Template binding is missing for tenant features: {string.Join(", ", enabledFeatures.Select(feature => feature.Id))}");
            Assert.Equal($"{module.SubPath}/Views/SharedTemplate.cshtml", binding.BindingSource);
        }

        async Task<ShapeTable> BuildTenantShapeTableAsync(IFeatureInfo[] enabledFeatures, bool includeTemplateBindings = true)
        {
            var shellFeaturesManager = new Mock<IShellFeaturesManager>();
            shellFeaturesManager.Setup(manager => manager.GetEnabledFeaturesAsync())
                .ReturnsAsync(enabledFeatures.Prepend(infrastructureFeature));

            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<IHostEnvironment>(new StubHostingEnvironment());
            services.AddSingleton<IExtensionManager>(extensionManager);
            services.AddSingleton(shellFeaturesManager.Object);
            services.AddSingleton<ITypeFeatureProvider, TypeFeatureProvider>();
            services.AddSingleton<ILocalLock, LocalLock>();
            services.AddScoped<IShapeTableManager, DefaultShapeTableManager>();
            services.AddKeyedSingleton<IDictionary<string, Task<ShapeTable>>>(nameof(DefaultShapeTableManager),
                new ConcurrentDictionary<string, Task<ShapeTable>>());
            if (includeTemplateBindings)
            {
                services.AddSingleton<IShapeTableProvider>(new ShapeTemplateBindingStrategy(
                    [new BasicShapeTemplateHarvester()],
                    shellFeaturesManager.Object,
                    [viewEngine],
                    fileProviderAccessor,
                    NullLogger<ShapeTemplateBindingStrategy>.Instance));
            }

            if (enabledFeatures.Contains(secondFeature))
            {
                services.AddSingleton<IShapeTableProvider>(new TestMultiFeatureShapeProvider([]));
            }

            using var serviceProvider = services.BuildServiceProvider();
            var typeFeatureProvider = serviceProvider.GetRequiredService<ITypeFeatureProvider>();
            typeFeatureProvider.TryAdd(typeof(ShapeTemplateBindingStrategy), infrastructureFeature);
            typeFeatureProvider.TryAdd(typeof(TestMultiFeatureShapeProvider), secondFeature);

            return await serviceProvider.GetRequiredService<IShapeTableManager>().GetShapeTableAsync(null);
        }
    }

    [Fact]
    public async Task GetShapeTable_FeatureWithoutShapes_IsHarvestedOnceUnlessItIsTheApplication()
    {
        // Arrange
        var hostEnvironment = new StubHostingEnvironment { ApplicationName = $"Application-{Guid.NewGuid():N}" };
        var moduleId = $"EmptyModule-{Guid.NewGuid():N}";
        var otherModuleId = $"OtherModule-{Guid.NewGuid():N}";

        // Act
        var firstTenant = await HarvestAsync(hostEnvironment.ApplicationName, moduleId);
        var secondTenant = await HarvestAsync(hostEnvironment.ApplicationName, moduleId, otherModuleId);
        var thirdTenant = await HarvestAsync(hostEnvironment.ApplicationName, moduleId, otherModuleId);

        // Assert
        Assert.Equal([hostEnvironment.ApplicationName, moduleId], firstTenant);
        Assert.Equal([hostEnvironment.ApplicationName, otherModuleId], secondTenant);
        Assert.Equal([hostEnvironment.ApplicationName], thirdTenant);

        async Task<IEnumerable<string>> HarvestAsync(params string[] extensionIds)
        {
            var features = extensionIds
                .Select(id => new TestModuleExtensionInfo(id) { Id = id })
                .Select(extension => (IFeatureInfo)new FeatureInfo(extension.Id, extension))
                .ToArray();

            var harvester = new EmptyHarvester(features);

            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<IHostEnvironment>(hostEnvironment);
            services.AddSingleton<IExtensionManager>(new TestExtensionManager(features));
            services.AddSingleton<IShellFeaturesManager, TestShellFeaturesManager>();
            services.AddSingleton<ITypeFeatureProvider, TypeFeatureProvider>();
            services.AddSingleton<ILocalLock, LocalLock>();
            services.AddSingleton<IShapeTableProvider>(harvester);
            services.AddScoped<IShapeTableManager, DefaultShapeTableManager>();
            services.AddKeyedSingleton<IDictionary<string, Task<ShapeTable>>>(nameof(DefaultShapeTableManager),
                new ConcurrentDictionary<string, Task<ShapeTable>>());

            using var serviceProvider = services.BuildServiceProvider();
            serviceProvider.GetRequiredService<ITypeFeatureProvider>().TryAdd(typeof(EmptyHarvester), features[0]);

            await serviceProvider.GetRequiredService<IShapeTableManager>().GetShapeTableAsync(null);

            return harvester.HarvestedFeatureIds;
        }
    }

    private sealed class EmptyHarvester : IShapeTableHarvester
    {
        private readonly IFeatureInfo[] _features;

        public EmptyHarvester(IFeatureInfo[] features)
        {
            _features = features;
        }

        public List<string> HarvestedFeatureIds { get; } = [];

        public ValueTask DiscoverAsync(ShapeTableBuilder builder)
        {
            HarvestedFeatureIds.AddRange(_features.Select(feature => feature.Id).Except(builder.ExcludedFeatureIds));

            return ValueTask.CompletedTask;
        }
    }

    // New test shape provider that can be registered in multiple features
    public class TestMultiFeatureShapeProvider : IShapeTableProvider
    {
        private readonly List<IFeatureInfo> _calledForFeatures;

        public TestMultiFeatureShapeProvider(List<IFeatureInfo> calledForFeatures)
        {
            _calledForFeatures = calledForFeatures;
        }

        public ValueTask DiscoverAsync(ShapeTableBuilder builder)
        {
            // Access the internal Feature property
            var feature = builder.Feature;

            if (feature != null)
            {
                _calledForFeatures.Add(feature);

                // Register a shape specific to this feature
                builder.Describe($"{feature.Id}Shape")
                    .From(feature)
                    .BoundAs(feature.Id, null);
            }

            return ValueTask.CompletedTask;
        }
    }

    public void Dispose()
    {
        (_serviceProvider as IDisposable)?.Dispose();
    }
}
