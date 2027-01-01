using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using OrchardCore.Environment.Shell;
using OrchardCore.Json;
using OrchardCore.Recipes.Models;
using OrchardCore.Sitemaps.Cache;
using OrchardCore.Sitemaps.Models;
using OrchardCore.Sitemaps.Recipes;
using OrchardCore.Sitemaps.Services;

namespace OrchardCore.Tests.Sitemaps;

public sealed class DefaultSitemapCacheProviderTests : IDisposable
{
    private readonly string _webRootPath;
    private readonly string _cacheRootPath;
    private readonly DefaultSitemapCacheProvider _provider;

    public DefaultSitemapCacheProviderTests()
    {
        _webRootPath = Path.Combine(Path.GetTempPath(), "oc-sitemap-cache-tests", Guid.NewGuid().ToString("N"), "wwwroot");
        _cacheRootPath = Path.Combine(_webRootPath, "Default", DefaultSitemapCacheProvider.SitemapCachePath);

        var environment = new Mock<IWebHostEnvironment>();
        environment.SetupGet(e => e.WebRootPath).Returns(_webRootPath);

        _provider = new DefaultSitemapCacheProvider(
            environment.Object,
            new ShellSettings { Name = "Default" },
            NullLogger<DefaultSitemapCacheProvider>.Instance);
    }

    public void Dispose()
    {
        var testRoot = Path.GetDirectoryName(_webRootPath);

        if (Directory.Exists(testRoot))
        {
            Directory.Delete(testRoot, recursive: true);
        }
    }

    [Fact]
    public async Task SetSitemapCacheAsync_ValidFileName_WritesFileInCacheRoot()
    {
        await SetCacheAsync("sitemap_123.xml");

        Assert.True(File.Exists(Path.Combine(_cacheRootPath, "sitemap_123.xml")));
        Assert.NotNull(await _provider.GetCachedSitemapAsync("sitemap_123.xml"));
    }

    [Theory]
    [InlineData("../evil_123.xml")]
    [InlineData("..\\evil_123.xml")]
    [InlineData("../../evil_123.xml")]
    [InlineData("sub/evil_123.xml")]
    [InlineData("..")]
    [InlineData(".")]
    [InlineData("")]
    public async Task SetSitemapCacheAsync_TraversalFileName_DoesNotWriteOutsideCacheRoot(string cacheFileName)
    {
        await SetCacheAsync(cacheFileName);

        Assert.False(File.Exists(Path.Combine(_webRootPath, "Default", "evil_123.xml")));
        Assert.False(File.Exists(Path.Combine(_webRootPath, "evil_123.xml")));
        Assert.Empty(Directory.GetFileSystemEntries(_cacheRootPath));
    }

    [Fact]
    public async Task SetSitemapCacheAsync_AbsoluteFileName_DoesNotWriteOutsideCacheRoot()
    {
        var outsidePath = Path.Combine(_webRootPath, "evil_123.xml");

        await SetCacheAsync(outsidePath);

        Assert.False(File.Exists(outsidePath));
        Assert.Empty(Directory.GetFileSystemEntries(_cacheRootPath));
    }

    [Theory]
    [InlineData("../outside.xml")]
    [InlineData("..\\outside.xml")]
    public async Task GetCachedSitemapAsync_TraversalFileName_ReturnsNull(string cacheFileName)
    {
        await File.WriteAllTextAsync(Path.Combine(_webRootPath, "Default", "outside.xml"), "<urlset />", TestContext.Current.CancellationToken);

        Assert.Null(await _provider.GetCachedSitemapAsync(cacheFileName));
    }

    [Theory]
    [InlineData("../outside.xml")]
    [InlineData("..\\outside.xml")]
    public async Task ClearSitemapCacheAsync_TraversalFileName_DoesNotDeleteOutsideFile(string cacheFileName)
    {
        var outsidePath = Path.Combine(_webRootPath, "Default", "outside.xml");
        await File.WriteAllTextAsync(outsidePath, "<urlset />", TestContext.Current.CancellationToken);

        await _provider.ClearSitemapCacheAsync(cacheFileName);

        Assert.True(File.Exists(outsidePath));
    }

    [Theory]
    [InlineData("../outside.xml")]
    [InlineData("..\\outside.xml")]
    public async Task PurgeAsync_TraversalFileName_FailsAndDoesNotDeleteOutsideFile(string cacheFileName)
    {
        var outsidePath = Path.Combine(_webRootPath, "Default", "outside.xml");
        await File.WriteAllTextAsync(outsidePath, "<urlset />", TestContext.Current.CancellationToken);

        var failed = await _provider.PurgeAsync(cacheFileName);

        Assert.True(failed);
        Assert.True(File.Exists(outsidePath));
    }

    [Fact]
    public async Task PurgeAsync_ValidFileName_DeletesFile()
    {
        await SetCacheAsync("sitemap_123.xml");

        var failed = await _provider.PurgeAsync("sitemap_123.xml");

        Assert.False(failed);
        Assert.False(File.Exists(Path.Combine(_cacheRootPath, "sitemap_123.xml")));
    }

    [Fact]
    public async Task CleanSitemapCacheAsync_InvalidCacheFiles_DeletesOnlyFilesInCacheRoot()
    {
        var outsidePath = Path.Combine(_webRootPath, "Default", "outside.xml");
        await File.WriteAllTextAsync(outsidePath, "<urlset />", TestContext.Current.CancellationToken);
        await SetCacheAsync("valid_1.xml");
        await SetCacheAsync("stale_2.xml");

        await _provider.CleanSitemapCacheAsync(["valid_1.xml", "../outside.xml"]);

        Assert.True(File.Exists(Path.Combine(_cacheRootPath, "valid_1.xml")));
        Assert.False(File.Exists(Path.Combine(_cacheRootPath, "stale_2.xml")));
        Assert.True(File.Exists(outsidePath));
    }

    [Theory]
    [InlineData("Blog", true)]
    [InlineData("My sitemap.v2", true)]
    [InlineData(null, true)]
    [InlineData("..", false)]
    [InlineData("../evil", false)]
    [InlineData("a..b", false)]
    [InlineData("sub/name", false)]
    [InlineData("sub\\name", false)]
    [InlineData("C:name", false)]
    [InlineData("name?", false)]
    [InlineData("name\0", false)]
    public void IsValidName_Name_ReturnsExpected(string name, bool expected)
    {
        Assert.Equal(expected, SitemapHelperService.IsValidName(name));
    }

    // The names of 3.x sitemaps that work on the platforms that allow them in a file name can still be imported.
    [Theory]
    [InlineData("Blog", true)]
    [InlineData("Blog: posts?", true)]
    [InlineData("../evil", false)]
    [InlineData("sub/name", false)]
    [InlineData("sub\\name", false)]
    public async Task SitemapsStep_Name_IsImportedWhenSafe(string name, bool isImported)
    {
        var sitemapManager = new Mock<ISitemapManager>();
        var localizer = new Mock<IStringLocalizer<SitemapsStep>>();
        localizer
            .Setup(l => l[It.IsAny<string>(), It.IsAny<object[]>()])
            .Returns<string, object[]>((value, arguments) => new LocalizedString(value, string.Format(CultureInfo.InvariantCulture, value, arguments)));

        var resolver = new DefaultJsonTypeInfoResolver();
        resolver.Modifiers.Add(typeInfo =>
        {
            if (typeInfo.Type == typeof(SitemapType))
            {
                typeInfo.PolymorphismOptions = new JsonPolymorphismOptions { DerivedTypes = { new JsonDerivedType(typeof(Sitemap), nameof(Sitemap)) } };
            }
        });

        var options = new DocumentJsonSerializerOptions();
        options.SerializerOptions.TypeInfoResolver = resolver;

        var context = new RecipeExecutionContext
        {
            Name = "Sitemaps",
            Step = new JsonObject
            {
                ["name"] = "Sitemaps",
                ["data"] = new JsonArray(new JsonObject { ["$type"] = nameof(Sitemap), ["Name"] = name }),
            },
        };

        await new SitemapsStep(sitemapManager.Object, Options.Create(options), localizer.Object).ExecuteAsync(context);

        sitemapManager.Verify(m => m.UpdateSitemapAsync(It.Is<SitemapType>(sitemap => sitemap.Name == name)), isImported ? Times.Once() : Times.Never());
        Assert.Equal(isImported, context.Errors.Count == 0);
    }

    private async Task SetCacheAsync(string cacheFileName)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("<urlset />"));

        await _provider.SetSitemapCacheAsync(stream, cacheFileName, TestContext.Current.CancellationToken);
    }
}
