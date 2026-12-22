using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using Microsoft.AspNetCore.Html;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Tests.Stubs;

namespace OrchardCore.Benchmarks;

/// <summary>
/// Measures the cost of the shape pipeline itself (creation, placement, template selection and rendering),
/// independently of any template engine: every template is a delegate that writes a static string.
/// The <c>DirectTemplate</c> benchmark is the floor, it is what a page would pay if templates were called directly.
/// </summary>
[MemoryDiagnoser]
public class ShapePipelineBenchmark
{
    private static readonly HtmlString s_html = new("<p>Hello</p>");

    // A realistic set of alternates for a content part shape rendered in the Summary display type,
    // as produced by ContentPartAlternatesFactory. None of them has a template, the base type is used.
    private static readonly AlternateSet s_partAlternates =
    [
        "TitlePart_Summary",
        "BlogPost__TitlePart",
        "BlogPost_Summary__TitlePart",
        "Content__TitlePart",
        "Content_Summary__TitlePart",
    ];

    private static readonly Shape s_layout = new("Layout");

    private readonly StringBuilder _buffer = new(4096);

    private StringWriter _output;
    private TestShapeRenderer _templates;
    private TestShapeRenderer _templatesWithSource;
    private IShapeRenderer _renderer;
    private IShapeRenderer _rendererWithSource;
    private FindPlacementDelegate _findPlacement;

    [GlobalSetup]
    public void Setup()
    {
        _output = new StringWriter(_buffer);

        _templates = CreateTemplates();
        _renderer = _templates.Renderer;

        // Simulates the Templates feature: another set of templates that is searched for every alternate.
        _templatesWithSource = CreateTemplates().AddTemplateSource(("Other", "<p>Other</p>"));
        _rendererWithSource = _templatesWithSource.Renderer;

        // What BaseDisplayManager.BindPlacementAsync() wires up: a resolver over the shape table.
        _findPlacement = (shapeType, differentiator, displayType, context) =>
            _templates.Describe(shapeType).Placement(new ShapePlacementContext(shapeType, displayType, differentiator, context.Shape));
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _templates.Dispose();
        _templatesWithSource.Dispose();
        _output.Dispose();
    }

    private static TestShapeRenderer CreateTemplates()
    {
        var templates = new TestShapeRenderer()
            .AddTemplate("TitlePart", WriteHtml)
            .AddTemplate("TextField", WriteHtml)
            .AddTemplate("Wrapper", static async context =>
            {
                context.Output.Write("<div>");
                await context.RenderChildContentAsync();
                context.Output.Write("</div>");
            })
            // Containers render their children, as the Zone and ContentZone shapes do.
            .AddTemplate("Zone", static context => context.RenderItemsAsync())
            .AddTemplate("ContentZone", static context => context.RenderItemsAsync())
            // A content shape renders its zones, as Content.Summary.cshtml does.
            .AddTemplate("Content", static async context =>
            {
                context.Output.Write("<article>");
                await context.RenderZoneAsync("Header");
                await context.RenderZoneAsync("Content");
                context.Output.Write("</article>");
            });

        // A placement.json-like rule chain: two predicates evaluated for each placed shape.
        var title = templates.Describe("TitlePart");
        var first = title.Placement;
        title.Placement = context => (context.DisplayType == "Detail" ? PlacementInfo.FromLocation("Header:5") : null) ?? first(context);
        var second = title.Placement;
        title.Placement = context => (context.Differentiator == "Other" ? PlacementInfo.FromLocation("-") : null) ?? second(context);

        templates.Describe("TextField");

        return templates;
    }

    // The cheapest possible template.
    private static ValueTask WriteHtml(ShapeRenderContext context)
    {
        context.Write(s_html);

        return ValueTask.CompletedTask;
    }

    private BuildDisplayContext CreateContext(Shape content)
        => new(content, "Summary", "", s_layout, null) { FindPlacement = _findPlacement };

    private static Shape CreatePartShape(bool withAlternates, bool withWrapper = false)
    {
        var shape = new Shape("TitlePart", new TitlePartViewModel { Title = "Hello" })
        {
            DisplayType = "Summary",
            Name = "TitlePart",
            Differentiator = "TitlePart",
        };

        if (withAlternates)
        {
            shape.AddAlternates(s_partAlternates);
        }

        if (withWrapper)
        {
            shape.AddWrapper("Wrapper");
        }

        return shape;
    }

    private ValueTask RenderAsync(IShapeRenderer renderer, Shape shape)
    {
        _buffer.Clear();

        return renderer.RenderAsync(shape, _output);
    }

    // --- Floor -------------------------------------------------------------------------------------------------

    [Benchmark(Baseline = true, Description = "Floor: write the content directly")]
    public void DirectTemplate()
    {
        _buffer.Clear();
        s_html.WriteTo(_output, System.Text.Encodings.Web.HtmlEncoder.Default);
    }

    // --- Creation ----------------------------------------------------------------------------------------------

    [Benchmark(Description = "Create: shape with a typed model")]
#pragma warning disable CA1822 // Mark members as static
    public Shape CreateShape() => new("TitlePart", new TitlePartViewModel { Title = "Hello" });
#pragma warning restore CA1822 // Mark members as static

    // --- Rendering one leaf shape ------------------------------------------------------------------------------

    [Benchmark(Description = "Render leaf: no alternates")]
    public ValueTask RenderLeaf() => RenderAsync(_renderer, CreatePartShape(withAlternates: false));

    [Benchmark(Description = "Render leaf: 5 alternates, none bound")]
    public ValueTask RenderLeafWithAlternates() => RenderAsync(_renderer, CreatePartShape(withAlternates: true));

    [Benchmark(Description = "Render leaf: 5 alternates + Templates source")]
    public ValueTask RenderLeafWithAlternatesAndSource() => RenderAsync(_rendererWithSource, CreatePartShape(withAlternates: true));

    [Benchmark(Description = "Render leaf: 5 alternates + 1 wrapper")]
    public ValueTask RenderLeafWithWrapper() => RenderAsync(_renderer, CreatePartShape(withAlternates: true, withWrapper: true));

    // --- Placing driver results --------------------------------------------------------------------------------

    [Benchmark(Description = "Place: ShapeResult.ApplyAsync (Initialize<TModel> + placement rules)")]
    public async Task<Shape> PlaceDriverResult()
    {
        var content = new Shape("Content") { ZoneType = "ContentZone" };
        await DisplayDriverStub.Instance.Build("TitlePart", "Content:5").ApplyAsync(CreateContext(content));

        return content;
    }

    // --- A content item -----------------------------------------------------------------------------------------

    [Benchmark(Description = "Content tree: build (6 results) and render 9 shapes")]
    public async Task BuildAndRenderContentTree()
    {
        var content = new Shape("Content") { ZoneType = "ContentZone", DisplayType = "Summary" };
        var context = CreateContext(content);
        var driver = DisplayDriverStub.Instance;

        await driver.Build("TitlePart", "Header:5").ApplyAsync(context);
        await driver.Build("TextField", "Content:1").ApplyAsync(context);
        await driver.Build("TextField", "Content:2").ApplyAsync(context);
        await driver.Build("TextField", "Content:3").ApplyAsync(context);
        await driver.Build("TextField", "Content:4").ApplyAsync(context);
        await driver.Build("TextField", "Content:5").ApplyAsync(context);

        await RenderAsync(_renderer, content);
    }

    public sealed class TitlePartViewModel
    {
        public string Title { get; set; }
    }

    private sealed class DisplayDriverStub : DisplayDriverBase
    {
        public static readonly DisplayDriverStub Instance = new();

        public ShapeResult Build(string shapeType, string location)
        {
            return Initialize<TitlePartViewModel>(shapeType, static model => model.Title = "Hello")
                .Location(location)
                .Differentiator(shapeType)
                .Displaying(static shape => { shape.AddAlternates(s_partAlternates); });
        }
    }
}
