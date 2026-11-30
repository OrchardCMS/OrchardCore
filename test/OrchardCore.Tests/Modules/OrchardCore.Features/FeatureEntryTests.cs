using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Extensions.Manifests;
using OrchardCore.Features.Models;
using OrchardCore.Features.ViewModels;
using OrchardCore.Modules.Manifest;
using FeaturesAdminController = OrchardCore.Features.Controllers.AdminController;

namespace OrchardCore.Tests.Modules.OrchardCore.Features;

public class FeatureEntryTests
{
    [Fact]
    public void CreateEntry_FeatureDeclaresLinks_UsesThem()
    {
        var entry = CreateEntry(
            new FeatureAttribute { Id = "Test.Feature", DocumentationUrl = "https://example.com/docs", VideoUrl = "https://example.com/video" },
            new ModuleAttribute { Id = "Test", DocumentationUrl = "https://example.com/module" });

        Assert.Equal("https://example.com/docs", entry.DocumentationUrl);
        Assert.Equal("https://example.com/video", entry.VideoUrl);
    }

    [Fact]
    public void CreateEntry_FeatureDeclaresNoLinks_UsesTheLinksOfItsModule()
    {
        var entry = CreateEntry(
            new FeatureAttribute { Id = "Test.Feature" },
            new ModuleAttribute { Id = "Test", DocumentationUrl = "https://example.com/module", VideoUrl = "https://example.com/module-video" });

        Assert.Equal("https://example.com/module", entry.DocumentationUrl);
        Assert.Equal("https://example.com/module-video", entry.VideoUrl);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("/relative/path")]
    [InlineData("ftp://example.com/file")]
    [InlineData("")]
    public void CreateEntry_LinkIsNotAnAbsoluteWebUrl_IsIgnored(string url)
    {
        var entry = CreateEntry(
            new FeatureAttribute { Id = "Test.Feature", DocumentationUrl = url, VideoUrl = url },
            new ModuleAttribute { Id = "Test" });

        Assert.Null(entry.DocumentationUrl);
        Assert.Null(entry.VideoUrl);
    }

    [Fact]
    public void CreateEntry_EnabledDependents_AreListedByName()
    {
        var dependentB = new FeatureInfo("Test.B", "B", 0, "Test", null, null, [], false, false, false);
        var dependentA = new FeatureInfo("Test.A", "A", 0, "Test", null, null, [], false, false, false);

        var entry = CreateEntry(new FeatureAttribute { Id = "Test.Feature" }, new ModuleAttribute { Id = "Test" }, [dependentB, dependentA]);

        Assert.Equal(["Test.A", "Test.B"], entry.EnabledDependents.Select(feature => feature.Id));
    }

    private static FeatureEntry CreateEntry(FeatureAttribute feature, ModuleAttribute module, IFeatureInfo[] enabledDependents = null)
    {
        module.Features.Add(feature);

        var extension = new ExtensionInfo("Test", new ManifestInfo(module), (manifest, extension) => []);
        var descriptor = new FeatureInfo(feature.Id, feature.Name, 0, "Test", feature.Description, extension, [], false, false, false);

        var moduleFeature = new ModuleFeature
        {
            Descriptor = descriptor,
            FeatureDependencies = [],
            EnabledDependentFeatures = enabledDependents ?? [],
        };

        var model = new FeaturesViewModel { Features = [moduleFeature] };

        return FeaturesAdminController.CreateEntry(model, moduleFeature, "Test", tenant: null);
    }
}
