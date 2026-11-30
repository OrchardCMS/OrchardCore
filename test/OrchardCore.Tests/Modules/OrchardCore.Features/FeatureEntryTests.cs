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
        var module = new ModuleAttribute { Id = "Test" };
        module.Videos.Add(new FeatureVideoAttribute("Test.Feature", "A video", url));

        var entry = CreateEntry(new FeatureAttribute { Id = "Test.Feature", DocumentationUrl = url }, module);

        Assert.Null(entry.DocumentationUrl);
        Assert.Empty(entry.Videos);
    }

    [Fact]
    public void CreateEntry_ModuleDeclaresVideos_ListsTheVideosOfTheFeatureInOrder()
    {
        var module = new ModuleAttribute { Id = "Test" };
        module.Videos.Add(new FeatureVideoAttribute("Test.Feature", "First", "https://www.youtube.com/watch?v=abc_DEF-123"));
        module.Videos.Add(new FeatureVideoAttribute("Test.Other", "Other feature", "https://www.youtube.com/watch?v=other"));
        module.Videos.Add(new FeatureVideoAttribute("Test.Feature", "Second", "https://example.com/watch/123"));

        var entry = CreateEntry(new FeatureAttribute { Id = "Test.Feature" }, module);

        Assert.Collection(
            entry.Videos,
            video =>
            {
                Assert.Equal("First", video.Title);
                Assert.Equal("https://www.youtube.com/watch?v=abc_DEF-123", video.Url);
                Assert.Equal(FeatureVideoPlayer.Embed, video.Player);
                Assert.Equal("https://www.youtube-nocookie.com/embed/abc_DEF-123", video.PlayerUrl);
            },
            video =>
            {
                Assert.Equal("Second", video.Title);
                Assert.Equal(FeatureVideoPlayer.None, video.Player);
                Assert.Null(video.PlayerUrl);
            });
    }

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=BmreMHrfixM", FeatureVideoPlayer.Embed, "https://www.youtube-nocookie.com/embed/BmreMHrfixM")]
    [InlineData("https://youtube.com/watch?v=BmreMHrfixM&t=30s", FeatureVideoPlayer.Embed, "https://www.youtube-nocookie.com/embed/BmreMHrfixM")]
    [InlineData("https://youtu.be/BmreMHrfixM", FeatureVideoPlayer.Embed, "https://www.youtube-nocookie.com/embed/BmreMHrfixM")]
    [InlineData("https://www.youtube-nocookie.com/embed/BmreMHrfixM", FeatureVideoPlayer.Embed, "https://www.youtube-nocookie.com/embed/BmreMHrfixM")]
    [InlineData("https://vimeo.com/76979871", FeatureVideoPlayer.Embed, "https://player.vimeo.com/video/76979871?dnt=1")]
    [InlineData("https://player.vimeo.com/video/76979871", FeatureVideoPlayer.Embed, "https://player.vimeo.com/video/76979871?dnt=1")]
    [InlineData("https://cdn.example.com/videos/intro.mp4", FeatureVideoPlayer.File, "https://cdn.example.com/videos/intro.mp4")]
    [InlineData("https://cdn.example.com/videos/intro.WEBM", FeatureVideoPlayer.File, "https://cdn.example.com/videos/intro.WEBM")]
    [InlineData("https://www.youtube.com/watch?v=bad%22id", FeatureVideoPlayer.None, null)]
    [InlineData("https://www.youtube.com/channel/abc", FeatureVideoPlayer.None, null)]
    [InlineData("https://vimeo.com/channels/staffpicks", FeatureVideoPlayer.None, null)]
    [InlineData("https://example.com/watch/123", FeatureVideoPlayer.None, null)]
    public void GetPlayer_Url_ReturnsHowTheVideoIsPlayed(string url, FeatureVideoPlayer expectedPlayer, string expectedUrl)
    {
        var (player, playerUrl) = FeaturesAdminController.GetPlayer(new Uri(url));

        Assert.Equal(expectedPlayer, player);
        Assert.Equal(expectedUrl, playerUrl);
    }

    [Fact]
    public void Module_FeatureVideoAttributes_AreReadFromTheAssembly()
    {
        var module = new global::OrchardCore.Modules.Module("OrchardCore.Features");

        Assert.Contains(module.ModuleInfo.Videos, video => video.FeatureId == "OrchardCore.Features");
    }

    [Fact]
    public void Modules_FeatureVideos_PresentAFeatureOfTheirModule()
    {
        var assemblies = Directory.GetFiles(AppContext.BaseDirectory, "OrchardCore.*.dll")
            .Select(Path.GetFileNameWithoutExtension)
            .ToArray();

        var checkedVideos = 0;

        foreach (var name in assemblies)
        {
            var assembly = System.Reflection.Assembly.Load(name);

            if (assembly.GetCustomAttributes(typeof(FeatureVideoAttribute), false).Length == 0)
            {
                continue;
            }

            var module = new global::OrchardCore.Modules.Module(name);
            var featureIds = module.ModuleInfo.Features.Select(feature => feature.Id).Append(module.ModuleInfo.Id).ToHashSet();

            foreach (var video in module.ModuleInfo.Videos)
            {
                Assert.True(featureIds.Contains(video.FeatureId), $"The video '{video.Title}' of {name} presents '{video.FeatureId}', which is not a feature of the module.");
                Assert.False(string.IsNullOrWhiteSpace(video.Title), $"A video of {name} has no title.");
                Assert.Equal(FeatureVideoPlayer.Embed, FeaturesAdminController.GetPlayer(new Uri(video.Url)).Player);
                checkedVideos++;
            }
        }

        Assert.True(checkedVideos > 100, $"Only {checkedVideos} videos were found in {assemblies.Length} assemblies.");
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
