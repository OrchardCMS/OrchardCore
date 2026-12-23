using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;
using Moq;
using OrchardCore.Benchmarks.Support;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display.Placement;
using OrchardCore.ContentManagement.Display.ViewModels;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Descriptors.ShapePlacementStrategy;
using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Shell;
using OrchardCore.Placements.Models;
using OrchardCore.Placements.Services;
using OrchardCore.Tests.Stubs;

namespace OrchardCore.Benchmarks;

/// <summary>
/// Measures how the placement of one shape is found, from the rules of a <c>placement.json</c> file and from the ones
/// of the Placements module.
/// </summary>
[MemoryDiagnoser]
public class PlacementBenchmark
{
    // 'TextField_Edit' has the shape of the rules of the SEO module, which has the most of them in the repository.
    private const string PlacementFile = """
        {
            "TitlePart": [ { "place": "Header:5", "displayType": "Summary" } ],
            "HtmlBodyPart": [ { "place": "Content:10", "displayType": "DetailAdmin", "contentType": "DashboardWidget" } ],
            "ContentPreview_Button": [ { "place": "-", "contentType": [ "DashboardWidget", "Menu" ] } ],
            "Banner": [ { "place": "Header:1", "path": [ "/about", "/blog/*" ] } ],
            "TextField_Edit": [
                { "place": "Parts:0", "differentiator": "SocialMetaSettings-DefaultMetaDescription" },
                { "place": "Parts:4", "differentiator": "SocialMetaSettings-OpenGraphType" },
                { "place": "Parts:5", "differentiator": "SocialMetaSettings-DefaultOpenGraphDescription" },
                { "place": "Parts:6", "differentiator": "SocialMetaSettings-OpenGraphSiteName" },
                { "place": "Parts:7", "differentiator": "SocialMetaSettings-OpenGraphAppId" },
                { "place": "Parts:9", "differentiator": "SocialMetaSettings-TwitterCard" },
                { "place": "Parts:10", "differentiator": "SocialMetaSettings-DefaultTwitterDescription" },
                { "place": "Parts:11", "differentiator": "SocialMetaSettings-TwitterCreator" },
                { "place": "Parts:12", "differentiator": "SocialMetaSettings-TwitterSite" },
                { "place": "Parts:14", "differentiator": "SocialMetaSettings-GoogleSchema" }
            ]
        }
        """;

    private readonly Shape _content = new("Content", new ContentItemViewModel(new ContentItem { ContentType = "BlogPost" }));

    private IPlacementNodeFilterProvider[] _filters;
    private IPlacementInfoResolver _fileResolver;
    private IPlacementInfoResolver _storedResolver;
    private PlacementsManager _placementsManager;

    [GlobalSetup]
    public async Task SetupAsync()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Path = "/blog/post-1";

        _filters =
        [
            new PathPlacementNodeFilterProvider(new FixedHttpContextAccessor { HttpContext = httpContext }),
            new ContentTypePlacementNodeFilterProvider(),
            new ContentPartPlacementNodeFilterProvider(),
        ];

        var shapeTable = new ShapeTable(await CreateDescriptorsAsync(), new Dictionary<string, ShapeBinding>());
        var provider = new ShapeTablePlacementProvider(new TestShapeTableManager(shapeTable), new MockThemeManager(Mock.Of<IExtensionInfo>(x => x.Id == "Theme")));
        _fileResolver = await provider.BuildPlacementInfoResolverAsync(context: null);

        var document = new PlacementsDocument();
        document.Placements["TextField"] =
        [
            new PlacementNode { Location = "Content:2", DisplayType = "Detail" },
            new PlacementNode { Location = "Content:5", Filters = { ["contentType"] = new[] { "BlogPost" } } },
        ];

        _placementsManager = new PlacementsManager(new FixedPlacementStore(document));
        _storedResolver = await new PlacementProvider(_placementsManager, _filters).BuildPlacementInfoResolverAsync(context: null);
    }

    private async Task<Dictionary<string, ShapeDescriptor>> CreateDescriptorsAsync()
    {
        var extension = Mock.Of<IExtensionInfo>(x => x.Id == "Module" && x.SubPath == "Module");
        var feature = Mock.Of<IFeatureInfo>(x => x.Id == "Module" && x.Extension == extension);
        var features = Mock.Of<IShellFeaturesManager>(x => x.GetEnabledFeaturesAsync() == Task.FromResult<IEnumerable<IFeatureInfo>>(new[] { feature }));
        var environment = new FakeWebHostEnvironment { ContentRootFileProvider = new PlacementFileProvider() };

        var builder = new ShapeTableBuilder(feature, []);
        await new ShapePlacementParsingStrategy(environment, features, _filters).DiscoverAsync(builder);

        return builder.BuildAlterations()
            .GroupBy(alteration => alteration.ShapeType)
            .ToDictionary(group => group.Key, group =>
            {
                var descriptor = new FeatureShapeDescriptor(feature, group.Key);

                foreach (var alteration in group)
                {
                    alteration.Alter(descriptor);
                }

                return (ShapeDescriptor)new ShapeDescriptorIndex(group.Key, [descriptor]);
            });
    }

    private PlacementInfo Resolve(IPlacementInfoResolver resolver, string shapeType, string displayType, string differentiator)
        => resolver.ResolvePlacement(new ShapePlacementContext(shapeType, displayType, differentiator, _content));

    [Benchmark(Baseline = true, Description = "placement.json: no rule for the type")]
    public PlacementInfo NoRule() => Resolve(_fileResolver, "LinkField", "Summary", "BlogPost-Link");

    [Benchmark(Description = "placement.json: 1 rule, matches")]
    public PlacementInfo OneRule() => Resolve(_fileResolver, "TitlePart", "Summary", "TitlePart");

    [Benchmark(Description = "placement.json: 10 rules, none matches")]
    public PlacementInfo TenRulesNone() => Resolve(_fileResolver, "TextField_Edit", "", "BlogPost-Subtitle");

    [Benchmark(Description = "placement.json: 10 rules, the first one matches")]
    public PlacementInfo TenRulesFirst() => Resolve(_fileResolver, "TextField_Edit", "", "SocialMetaSettings-DefaultMetaDescription");

    [Benchmark(Description = "placement.json: content type filter")]
    public PlacementInfo ContentTypeFilter() => Resolve(_fileResolver, "ContentPreview_Button", "SummaryAdmin", "ContentPreview_Button");

    [Benchmark(Description = "placement.json: content type filter of another display type")]
    public PlacementInfo ContentTypeFilterOtherDisplayType() => Resolve(_fileResolver, "HtmlBodyPart", "Summary", "HtmlBodyPart");

    [Benchmark(Description = "placement.json: path filter")]
    public PlacementInfo PathFilter() => Resolve(_fileResolver, "Banner", "Detail", "Banner");

    [Benchmark(Description = "Placements module: 2 rules, content type filter")]
    public PlacementInfo Stored() => Resolve(_storedResolver, "TextField", "Summary", "BlogPost-Subtitle");

    // The provider is a scoped service.
    [Benchmark(Description = "Placements module: first shape of a request")]
    public async Task<PlacementInfo> StoredInNewRequest()
    {
        var resolver = await new PlacementProvider(_placementsManager, _filters).BuildPlacementInfoResolverAsync(context: null);

        return Resolve(resolver, "TextField", "Summary", "BlogPost-Subtitle");
    }

    // 'HttpContextAccessor' doesn't flow the context from the setup to the benchmarks.
    private sealed class FixedHttpContextAccessor : IHttpContextAccessor
    {
        public HttpContext HttpContext { get; set; }
    }

    private sealed class FixedPlacementStore : IPlacementStore
    {
        private readonly Task<PlacementsDocument> _document;

        public FixedPlacementStore(PlacementsDocument document)
        {
            _document = Task.FromResult(document);
        }

        public Task<PlacementsDocument> LoadPlacementsAsync() => _document;

        public Task<PlacementsDocument> GetPlacementsAsync() => _document;

        public Task SavePlacementsAsync(PlacementsDocument placementsDocument) => Task.CompletedTask;
    }

    private sealed class PlacementFileProvider : IFileProvider
    {
        public IDirectoryContents GetDirectoryContents(string subpath) => NotFoundDirectoryContents.Singleton;

        public IFileInfo GetFileInfo(string subpath) => new PlacementFileInfo();

        public IChangeToken Watch(string filter) => NullChangeToken.Singleton;
    }

    private sealed class PlacementFileInfo : IFileInfo
    {
        public bool Exists => true;

        public long Length => PlacementFile.Length;

        public string PhysicalPath => null;

        public string Name => "placement.json";

        public System.DateTimeOffset LastModified => default;

        public bool IsDirectory => false;

        public Stream CreateReadStream() => new MemoryStream(Encoding.UTF8.GetBytes(PlacementFile));
    }
}
