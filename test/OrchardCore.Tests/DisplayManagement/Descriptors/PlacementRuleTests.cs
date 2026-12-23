using System.Text.Json;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display.Placement;
using OrchardCore.ContentManagement.Display.ViewModels;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Descriptors.ShapePlacementStrategy;
using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Shell;

namespace OrchardCore.Tests.DisplayManagement.Descriptors;

public sealed class PlacementRuleTests
{
    [Theory]
    [InlineData("""{ }""", true)]
    [InlineData("""{ "displayType": "Summary" }""", true)]
    [InlineData("""{ "displayType": "Detail" }""", false)]
    [InlineData("""{ "differentiator": "BlogPost-Subtitle" }""", true)]
    [InlineData("""{ "differentiator": "BlogPost-Other" }""", false)]
    [InlineData("""{ "displayType": "Summary", "differentiator": "BlogPost-Other" }""", false)]
    [InlineData("""{ "displayType": "Detail", "contentType": "BlogPost" }""", false)]
    [InlineData("""{ "contentType": "BlogPost" }""", true)]
    [InlineData("""{ "contentType": [ "Article", "BlogPost" ] }""", true)]
    [InlineData("""{ "contentType": "Article" }""", false)]
    [InlineData("""{ "contentType": "blog*" }""", true)]
    [InlineData("""{ "contentType": "Art*" }""", false)]
    [InlineData("""{ "contentType": "Widget" }""", true)]
    [InlineData("""{ "contentType": "Wid*" }""", true)]
    [InlineData("""{ "contentType": [ ] }""", false)]
    [InlineData("""{ "contentPart": "TitlePart" }""", true)]
    [InlineData("""{ "contentPart": [ "BodyPart", "TitlePart" ] }""", true)]
    [InlineData("""{ "contentPart": "BodyPart" }""", false)]
    [InlineData("""{ "contentType": "BlogPost", "contentPart": "BodyPart" }""", false)]
    [InlineData("""{ "contentType": "BlogPost", "contentPart": "TitlePart" }""", true)]
    [InlineData("""{ "unknown": "Value" }""", true)]
    public void IsMatch_ContentShape_MatchesAllTheConditions(string json, bool expected)
    {
        var contentItem = new ContentItem { ContentType = "BlogPost" };
        contentItem.Weld("TitlePart", new ContentPart());

        var content = new Shape("Content", new ContentItemViewModel(contentItem) { Stereotype = "Widget" });

        Assert.Equal(expected, CreateRule(json).IsMatch(CreateContext(content)));
    }

    [Fact]
    public void IsMatch_ContentFilterWithoutContent_DoesNotMatch()
    {
        Assert.False(CreateRule("""{ "contentType": "*" }""").IsMatch(CreateContext(new Shape("Site"))));
        Assert.False(CreateRule("""{ "contentType": "*" }""").IsMatch(CreateContext(content: null)));
        Assert.False(CreateRule("""{ "contentPart": "TitlePart" }""").IsMatch(CreateContext(content: null)));
    }

    [Theory]
    [InlineData("\"~/my-blog\"", "/my-blog/", true)]
    [InlineData("\"~/my-blog/\"", "/my-blog", true)]
    [InlineData("\"my-blog\"", "/My-Blog", true)]
    [InlineData("\"/my-blog\"", "/my-blog/my-post", false)]
    [InlineData("\"~/my-blog*\"", "/my-blog/", true)]
    [InlineData("\"~/my-blog*\"", "/my-blog/my-post", true)]
    [InlineData("\"~/my-blog*\"", "/my-blog123", true)]
    [InlineData("\"~/my-blog/*\"", "/my-blog/", true)]
    [InlineData("\"~/my-blog/*\"", "/my-blog123", false)]
    [InlineData("\"~/my-blog/*\"", "/my-blog", false)]
    [InlineData("[ \"/about\", \"/my-blog/*\" ]", "/my-blog", false)]
    [InlineData("[ \"/about\", \"/my-blog/*\" ]", "/my-blog/my-post", true)]
    [InlineData("[ \"/about\", \"/my-blog/*\" ]", "/about/", true)]
    [InlineData("\"/\"", "/", true)]
    [InlineData("\"/\"", "/about", false)]
    [InlineData("\"*\"", "/about", true)]
    public void IsMatch_PathFilter_MatchesTheRequestPath(string expression, string requestPath, bool expected)
    {
        var rule = CreateRule($$"""{ "path": {{expression}} }""", requestPath);

        Assert.Equal(expected, rule.IsMatch(CreateContext(content: null)));
    }

    [Fact]
    public void IsMatch_PathFilterWithoutRequest_DoesNotMatch()
    {
        Assert.False(CreateRule("""{ "path": "*" }""", requestPath: null).IsMatch(CreateContext(content: null)));
    }

    [Fact]
    public void IsMatch_SeveralProvidersOfAFilter_MatchesAnyOfThem()
    {
        var node = JsonSerializer.Deserialize<PlacementNode>("""{ "custom": "B" }""");
        IPlacementNodeFilterProvider[] providers = [new CustomFilterProvider("A"), new CustomFilterProvider("B")];

        Assert.True(new PlacementRule(node, providers).IsMatch(CreateContext(content: null)));
        Assert.False(new PlacementRule(node, [providers[0], providers[0]]).IsMatch(CreateContext(content: null)));
    }

    [Fact]
    public void IsMatch_CalledSeveralTimes_CreatesTheFilterOnce()
    {
        var provider = new CustomFilterProvider("A");
        var rule = new PlacementRule(JsonSerializer.Deserialize<PlacementNode>("""{ "custom": "A" }"""), [provider]);

        Assert.True(rule.IsMatch(CreateContext(content: null)));
        Assert.True(rule.IsMatch(CreateContext(content: null)));
        Assert.Equal(1, provider.CreatedFilters);
    }

    [Theory]
    [InlineData("Summary", "", "Content:3")]
    [InlineData("Detail", "", "Content:2")]
    [InlineData("Detail", "Hidden", "-")]
    [InlineData("SummaryAdmin", "", null)]
    public async Task DiscoverAsync_SeveralRulesForAType_TheLastOneThatMatchesWins(string displayType, string differentiator, string expected)
    {
        // Arrange
        var descriptor = await DiscoverAsync("""
            {
                "TitlePart": [
                    { "place": "Content:1", "displayType": "Summary" },
                    { "place": "Content:2", "displayType": "Detail" },
                    { "place": "Content:3", "displayType": "Summary" },
                    { "place": "-", "differentiator": "Hidden" }
                ]
            }
            """);

        // Act
        var placement = descriptor.Placement(new ShapePlacementContext("TitlePart", displayType, differentiator, zoneShape: null));

        // Assert
        Assert.Equal(expected, placement?.Location);
    }

    private static async Task<ShapeDescriptor> DiscoverAsync(string placementFile)
    {
        var file = new Mock<IFileInfo>();
        file.SetupGet(x => x.Exists).Returns(true);
        file.Setup(x => x.CreateReadStream()).Returns(() => new MemoryStream(Encoding.UTF8.GetBytes(placementFile)));

        var fileProvider = Mock.Of<IFileProvider>(x => x.GetFileInfo(It.IsAny<string>()) == file.Object);
        var extension = Mock.Of<IExtensionInfo>(x => x.Id == "Module" && x.SubPath == "Module");
        var feature = Mock.Of<IFeatureInfo>(x => x.Id == "Module" && x.Extension == extension);
        var features = Mock.Of<IShellFeaturesManager>(x => x.GetEnabledFeaturesAsync() == Task.FromResult<IEnumerable<IFeatureInfo>>(new[] { feature }));
        var environment = Mock.Of<IHostEnvironment>(x => x.ContentRootFileProvider == fileProvider);

        var builder = new ShapeTableBuilder(feature, []);
        await new ShapePlacementParsingStrategy(environment, features, []).DiscoverAsync(builder);

        var descriptor = new FeatureShapeDescriptor(feature, "TitlePart");
        Assert.Single(builder.BuildAlterations()).Alter(descriptor);

        return descriptor;
    }

    private static PlacementRule CreateRule(string json, string requestPath = "/")
    {
        var httpContext = requestPath is null ? null : new DefaultHttpContext { Request = { Path = requestPath } };

        return new PlacementRule(
            JsonSerializer.Deserialize<PlacementNode>(json),
            [
                new PathPlacementNodeFilterProvider(Mock.Of<IHttpContextAccessor>(x => x.HttpContext == httpContext)),
                new ContentTypePlacementNodeFilterProvider(),
                new ContentPartPlacementNodeFilterProvider(),
            ]);
    }

    private static ShapePlacementContext CreateContext(Shape content)
        => new("TextField", "Summary", "BlogPost-Subtitle", content);

    private sealed class CustomFilterProvider : IPlacementNodeFilterProvider
    {
        private readonly string _value;

        public CustomFilterProvider(string value)
        {
            _value = value;
        }

        public string Key => "custom";

        public int CreatedFilters { get; private set; }

        public Func<ShapePlacementContext, bool> CreateFilter(object expression)
        {
            CreatedFilters++;
            var values = PlacementFilterExpression.GetValues(expression);

            return _ => values.Contains(_value);
        }
    }
}
