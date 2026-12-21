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
    public void CreateEntry_FeatureDeclaresDocumentation_UsesIt()
    {
        var entry = CreateEntry(
            new FeatureAttribute { Id = "Test.Feature", DocumentationUrl = "https://example.com/docs" },
            new ModuleAttribute { Id = "Test", DocumentationUrl = "https://example.com/module" });

        Assert.Equal("https://example.com/docs", entry.DocumentationUrl);
    }

    [Fact]
    public void CreateEntry_FeatureDeclaresNoDocumentation_UsesTheDocumentationOfItsModule()
    {
        var entry = CreateEntry(
            new FeatureAttribute { Id = "Test.Feature" },
            new ModuleAttribute { Id = "Test", DocumentationUrl = "https://example.com/module" });

        Assert.Equal("https://example.com/module", entry.DocumentationUrl);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("/relative/path")]
    [InlineData("ftp://example.com/file")]
    [InlineData("")]
    public void CreateEntry_LinkIsNotAnAbsoluteWebUrl_IsIgnored(string url)
    {
        var entry = CreateEntry(new FeatureAttribute { Id = "Test.Feature", DocumentationUrl = url }, new ModuleAttribute { Id = "Test" });

        Assert.Null(entry.DocumentationUrl);
    }

    [Fact]
    public void Modules_Features_LinkToAPageOfTheDocumentation()
    {
        var docs = FindDocumentationFolder();

        // The samples are not part of the CMS.
        string[] samples = ["OrchardCore.Demo", "OrchardCore.Mvc.HelloWorld"];

        var checkedFeatures = 0;

        foreach (var name in Directory.GetFiles(AppContext.BaseDirectory, "OrchardCore.*.dll").Select(Path.GetFileNameWithoutExtension))
        {
            var assembly = System.Reflection.Assembly.Load(name);

            if (samples.Contains(name) || assembly.GetCustomAttributes(typeof(ModuleAttribute), false).Length == 0)
            {
                continue;
            }

            var moduleInfo = new global::OrchardCore.Modules.Module(name).ModuleInfo;

            // A module declaring no feature is a feature itself.
            var features = moduleInfo.Features.Count > 0 ? moduleInfo.Features : [moduleInfo];

            foreach (var feature in features)
            {
                var url = string.IsNullOrEmpty(feature.DocumentationUrl) ? moduleInfo.DocumentationUrl : feature.DocumentationUrl;

                Assert.False(string.IsNullOrEmpty(url), $"The feature '{feature.Id}' of {name} has no documentation link.");
                Assert.StartsWith(ManifestConstants.OrchardCoreDocumentation, url);

                // A page of the documentation is a Markdown file, or the README.md or index.md file of a folder.
                var page = url[ManifestConstants.OrchardCoreDocumentation.Length..].Split('#')[0].TrimEnd('/');
                var path = Path.Combine(docs, page.Replace('/', Path.DirectorySeparatorChar));

                Assert.True(
                    File.Exists(path + ".md") || File.Exists(Path.Combine(path, "README.md")) || File.Exists(Path.Combine(path, "index.md")),
                    $"The feature '{feature.Id}' of {name} links to '{url}', which is not a page of the documentation.");

                checkedFeatures++;
            }
        }

        Assert.True(checkedFeatures > 150, $"Only {checkedFeatures} features were found.");
    }

    [Fact]
    public void CreateEntry_EnabledDependents_AreListedByName()
    {
        var dependentB = new FeatureInfo("Test.B", "B", 0, "Test", null, null, [], false, false, false);
        var dependentA = new FeatureInfo("Test.A", "A", 0, "Test", null, null, [], false, false, false);

        var entry = CreateEntry(new FeatureAttribute { Id = "Test.Feature" }, new ModuleAttribute { Id = "Test" }, [dependentB, dependentA]);

        Assert.Equal(["Test.A", "Test.B"], entry.EnabledDependents.Select(feature => feature.Id));
    }

    private static string FindDocumentationFolder()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            var docs = Path.Combine(directory.FullName, "src", "docs");

            if (Directory.Exists(docs))
            {
                return docs;
            }
        }

        throw new DirectoryNotFoundException("The src/docs folder of the repository was not found.");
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
