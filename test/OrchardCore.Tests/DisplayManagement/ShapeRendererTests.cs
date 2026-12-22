using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.AspNetCore.Html;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.Telemetry;
using OrchardCore.Tests.Stubs;

namespace OrchardCore.Tests.DisplayManagement;

public class ShapeRendererTests
{
    [Fact]
    public async Task RenderAsync_ShapeWithTemplate_WritesTheTemplate()
    {
        using var renderer = new TestShapeRenderer().AddTemplate("Foo", "Hi there!");

        Assert.Equal("Hi there!", await renderer.RenderAsync(new Shape("Foo")));
    }

    [Fact]
    public async Task RenderAsync_NullShape_WritesNothing()
    {
        using var renderer = new TestShapeRenderer();

        Assert.Empty(await renderer.RenderAsync(null));
    }

    [Fact]
    public async Task RenderAsync_HtmlAndText_OnlyEncodesTheText()
    {
        using var renderer = new TestShapeRenderer();

        Assert.Equal("<b>Bold</b>", await renderer.RenderAsync(Shape.FromHtml(new HtmlString("<b>Bold</b>"))));
        Assert.Equal("&lt;b&gt;Bold&lt;/b&gt;", await renderer.RenderAsync(Shape.FromText("<b>Bold</b>")));
    }

    [Fact]
    public async Task RenderAsync_TypedModel_IsGivenToTheTemplate()
    {
        using var renderer = new TestShapeRenderer().AddTemplate("Greeting", context =>
        {
            context.Write(context.GetModel<GreetingViewModel>().Name);

            return ValueTask.CompletedTask;
        });

        Assert.Equal("Hello &amp; goodbye", await renderer.RenderAsync(new Shape("Greeting", new GreetingViewModel { Name = "Hello & goodbye" })));
    }

    [Theory]
    [InlineData("foo", "Foo")]
    [InlineData("Foo__2", "Foo")]
    [InlineData("Foo__2__3", "Foo")]
    [InlineData("Foo__1", "Foo__1")]
    [InlineData("Foo__1__3", "Foo__1")]
    public async Task RenderAsync_ShapeType_UsesTheMostSpecificTemplate(string shapeType, string expected)
    {
        using var renderer = new TestShapeRenderer()
            .AddTemplate("Foo", "Foo")
            .AddTemplate("Foo__1", "Foo__1");

        Assert.Equal(expected, await renderer.RenderAsync(new Shape(shapeType)));
    }

    [Fact]
    public async Task RenderAsync_SeveralAlternates_UsesTheLastOneWithATemplate()
    {
        using var renderer = new TestShapeRenderer()
            .AddTemplate("Foo", "Hi there!")
            .AddTemplate("Foo__1", "Hello (1)!")
            .AddTemplate("Foo__2", "Hello (2)!");

        var shape = new Shape("Foo") { Alternates = ["Foo__1", "Foo__2", "Foo__3"] };

        Assert.Equal("Hello (2)!", await renderer.RenderAsync(shape));
    }

    [Fact]
    public async Task RenderAsync_TypeWithoutTemplate_UsesTheOneOfAnAlternate()
    {
        using var renderer = new TestShapeRenderer().AddTemplate("Bar", "Bar");

        Assert.Equal("Bar", await renderer.RenderAsync(new Shape("Foo") { Alternates = ["Bar"] }));
    }

    [Fact]
    public async Task RenderAsync_NoTemplate_Throws()
    {
        using var renderer = new TestShapeRenderer().AddTemplate("Foo", "Foo");

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => renderer.RenderAsync(new Shape("Missing")));

        Assert.Contains("'Missing'", exception.Message);
    }

    [Fact]
    public async Task RenderAsync_TemplateSource_ReplacesTheTemplatesOfTheTheme()
    {
        using var renderer = new TestShapeRenderer()
            .AddTemplate("Foo", "theme")
            .AddTemplate("Foo__1", "theme alternate")
            .AddTemplate("Bar", "theme bar")
            .AddTemplateSource(("Foo", "source"), ("Baz", "source baz"));

        Assert.Equal("source", await renderer.RenderAsync(new Shape("Foo")));
        Assert.Equal("source baz", await renderer.RenderAsync(new Shape("Baz")));
        Assert.Equal("theme bar", await renderer.RenderAsync(new Shape("Bar")));

        // An alternate has a higher priority than the type, wherever its template comes from.
        Assert.Equal("theme alternate", await renderer.RenderAsync(new Shape("Foo") { Alternates = ["Foo__1"] }));
    }

    [Fact]
    public async Task RenderAsync_SeveralTemplateSources_UsesTheFirstOne()
    {
        using var renderer = new TestShapeRenderer()
            .AddTemplateSource(("Foo", "first"))
            .AddTemplateSource(("Foo", "second"), ("Bar", "second bar"));

        Assert.Equal("first", await renderer.RenderAsync(new Shape("Foo")));
        Assert.Equal("second bar", await renderer.RenderAsync(new Shape("Bar")));
    }

    [Fact]
    public async Task RenderAsync_DisplayingHandlers_RunInOrderBeforeTheTemplateIsChosen()
    {
        using var renderer = new TestShapeRenderer()
            .AddTemplate("Foo", "Foo")
            .AddTemplate("Foo__Type", "Foo__Type")
            .AddTemplate("Foo__Shape", "Foo__Shape");

        var calls = new List<string>();

        renderer.Describe("Foo").Displaying =
        [
            async context =>
            {
                await Task.Yield();
                calls.Add("type 1");
                context.Shape.AddAlternate("Foo__Type");
            },
            context =>
            {
                calls.Add("type 2");

                return ValueTask.CompletedTask;
            },
        ];

        var shape = new Shape("Foo").OnDisplaying(async shape =>
        {
            await Task.Yield();
            calls.Add("shape");
            shape.AddAlternate("Foo__Shape");
        });

        Assert.Equal("Foo__Shape", await renderer.RenderAsync(shape));
        Assert.Equal(["type 1", "type 2", "shape"], calls);

        // They change the shape, so they run once.
        Assert.Equal("Foo__Shape", await renderer.RenderAsync(shape));
        Assert.Equal(3, calls.Count);
    }

    [Fact]
    public async Task RenderAsync_TypeWithSuffix_RunsTheHandlersOfItsBaseType()
    {
        using var renderer = new TestShapeRenderer().AddTemplate("Foo", "Foo").AddTemplate("Bar", "Bar");
        renderer.Describe("Foo").Displaying = [context => { context.Shape.AddAlternate("Bar"); return ValueTask.CompletedTask; }];

        Assert.Equal("Bar", await renderer.RenderAsync(new Shape("Foo__1")));
    }

    [Fact]
    public async Task RenderAsync_HandlerThrows_DoesNotRenderTheShape()
    {
        using var renderer = new TestShapeRenderer().AddTemplate("Foo", "Foo");
        var shape = new Shape("Foo").OnDisplaying(_ => throw new InvalidOperationException("Failed."));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => renderer.RenderAsync(shape));

        Assert.Equal("Failed.", exception.Message);
    }

    [Fact]
    public async Task RenderAsync_Wrappers_RenderAroundTheShape()
    {
        using var renderer = new TestShapeRenderer()
            .AddTemplate("Foo", "foo")
            .AddTemplate("TypeWrapper", context => WrapAsync(context, "type"))
            .AddTemplate("InnerWrapper", context => WrapAsync(context, "inner"))
            .AddTemplate("OuterWrapper", context => WrapAsync(context, "outer"));

        renderer.Describe("Foo").Wrappers = ["TypeWrapper"];

        // A wrapper without a template is ignored.
        var shape = new Shape("Foo").AddWrapper("InnerWrapper").AddWrapper("MissingWrapper").AddWrapper("OuterWrapper");

        Assert.Equal("<outer><inner><type>foo</type></inner></outer>", await renderer.RenderAsync(shape));

        static async ValueTask WrapAsync(ShapeRenderContext context, string name)
        {
            context.Write(new HtmlString($"<{name}>"));
            await context.RenderChildContentAsync();
            context.Write(new HtmlString($"</{name}>"));
        }
    }

    [Fact]
    public async Task RenderAsync_ItemsAndZones_RendersThemInOrder()
    {
        using var renderer = new TestShapeRenderer()
            .AddTemplate("Page", async context =>
            {
                await context.RenderZoneAsync("Header");
                context.Write(" | ");
                await context.RenderItemsAsync();
                context.Write(" | ");
                await context.RenderZoneAsync("Missing");
                await context.RenderZoneAsync("Footer");
            })
            .AddTemplate("Zone", context => context.RenderItemsAsync())
            .AddTemplate("Slow", async context =>
            {
                await Task.Yield();
                context.Write("slow");
            });

        var shape = new Shape("Page").Add("2", "2").Add(new Shape("Slow"), "1").Add("3", "3");
        shape.GetOrAddZone("Header").Add("header");
        shape.GetOrAddZone("Footer").Add("last", "10").Add("first", "5");

        Assert.Equal("header | slow23 | firstlast", await renderer.RenderAsync(shape));
    }

    [Fact]
    public async Task RenderAsync_ShapeRenderedAsAnotherType_UsesTheTemplateAndTheHandlersOfTheType()
    {
        using var renderer = new TestShapeRenderer()
            .AddTemplate("First", context => context.RenderAsync(context.Shape.WithType("Second")))
            .AddTemplate("Second", context => context.RenderAsync(context.Shape.WithType("Third")))
            .AddTemplate("Third", context =>
            {
                context.Write($"{context.GetModel<GreetingViewModel>().Name} {context.Shape.Alternates}");

                return ValueTask.CompletedTask;
            });

        var displaying = new List<string>();

        foreach (var shapeType in (string[])["First", "Second", "Third"])
        {
            renderer.Describe(shapeType).Displaying = [RecordType];
        }

        ValueTask RecordType(ShapeDisplayContext context)
        {
            displaying.Add(context.Shape.Type);

            return ValueTask.CompletedTask;
        }

        var shape = new Shape("First", new GreetingViewModel { Name = "Hello" }).AddAlternate("First__1");

        Assert.Equal("Hello ", await renderer.RenderAsync(shape));
        Assert.Equal(["First", "Second", "Third"], displaying);
        Assert.Equal("First", shape.Type);
    }

    [Fact]
    public async Task RenderAsync_Filters_RunAroundEachShape()
    {
        var calls = new List<string>();
        using var renderer = new TestShapeRenderer()
            .AddTemplate("Parent", context => context.RenderItemsAsync())
            .AddTemplate("Child", "child")
            .AddFilter(new TestFilter("outer", calls))
            .AddFilter(new TestFilter("inner", calls));

        var shape = new Shape("Parent").Add(new Shape("Child")).Add("text");

        Assert.Equal("childtext", await renderer.RenderAsync(shape));

        // Some content has no template to run around.
        Assert.Equal(
            ["outer > Parent", "inner > Parent", "outer > Child", "inner > Child", "inner < Child", "outer < Child", "inner < Parent", "outer < Parent"],
            calls);
    }

    [Fact]
    public async Task RenderAsync_FilterDoesNotCallTheNextOne_ReplacesTheShape()
    {
        using var renderer = new TestShapeRenderer().AddTemplate("Foo", "Foo").AddFilter(new ReplacingFilter());
        var displaying = false;
        var shape = new Shape("Foo").OnDisplaying(_ =>
        {
            displaying = true;

            return ValueTask.CompletedTask;
        });

        Assert.Equal("replaced", await renderer.RenderAsync(shape));
        Assert.False(displaying);
    }

    [Fact]
    public async Task CaptureAsync_Shape_ReturnsContentThatCanBeWrittenSeveralTimes()
    {
        using var renderer = new TestShapeRenderer().AddTemplate("Foo", async context =>
        {
            context.Write("<");
            await Task.Yield();
            context.Write(new HtmlString("<br>"));
        });

        var content = await renderer.Renderer.CaptureAsync(new Shape("Foo"));

        Assert.Equal("&lt;<br>", ToHtml(content));
        Assert.Equal("&lt;<br>", ToHtml(content));

        static string ToHtml(IHtmlContent content)
        {
            using var writer = new StringWriter();
            content.WriteTo(writer, HtmlEncoder.Default);

            return writer.ToString();
        }
    }

    [Fact]
    public async Task RenderToStringAsync_ShapeOrNull_ReturnsTheHtml()
    {
        using var renderer = new TestShapeRenderer()
            .AddTemplate("Zone", context => context.RenderItemsAsync())
            .AddTemplate("Fields", "<p>Fields &amp; values</p>");

        var holder = new Shape("Editor");
        holder.GetOrAddZone("Content").Add(new Shape("Fields"));

        Assert.Equal("<p>Fields &amp; values</p>", await renderer.Renderer.RenderToStringAsync(holder.GetZone("Content")));
        Assert.Empty(await renderer.Renderer.RenderToStringAsync(holder.GetZone("Actions")));
    }

    [Theory]
    [InlineData("Views/Foo.cshtml", "razor")]
    [InlineData("Views/Foo.liquid", "liquid")]
    [InlineData("OrchardCore.Foo.FooShapes::Foo", "code")]
    public async Task RenderAsync_DebugInformation_WritesTheTemplateAroundTheShape(string source, string engine)
    {
        using var renderer = new TestShapeRenderer { Options = { WriteShapeDebugInformation = true } }
            .AddTemplate("Foo", "Hi there!", source);

        Assert.Equal(
            $"<!--shape-start type:Foo bindings:Foo => {source} ({engine}) -->Hi there!<!--shape-end type:Foo -->",
            await renderer.RenderAsync(new Shape("Foo")));
    }

    [Fact]
    public async Task RenderAsync_DebugInformationOfAnAlternate_WritesTheTemplateThatIsUsed()
    {
        using var renderer = new TestShapeRenderer { Options = { WriteShapeDebugInformation = true } }
            .AddTemplate("Foo", "Default", "Views/Foo.cshtml")
            .AddTemplate("Foo__Alternate", "Alternate", "Views/Foo-Alternate.cshtml")
            .AddTemplate("Wrapper", context => context.RenderChildContentAsync(), "Views/Wrapper.cshtml");

        var shape = new Shape("Foo").AddWrapper("Wrapper").OnDisplaying(shape =>
        {
            shape.AddAlternate("Foo__Alternate");

            return ValueTask.CompletedTask;
        });

        Assert.Equal(
            "<!--shape-start type:Foo bindings:Foo__Alternate => Views/Foo-Alternate.cshtml (razor) | Wrapper => Views/Wrapper.cshtml (razor) -->Alternate<!--shape-end type:Foo -->",
            await renderer.RenderAsync(shape));
    }

    [Fact]
    public async Task RenderAsync_DiagnosticsListened_RecordsActivityAndMetrics()
    {
        // A shape type only rendered by this test, as the listeners also observe the shapes rendered by other tests.
        const string shapeType = "DiagnosticsFoo";

        using var renderer = new TestShapeRenderer().AddTemplate(shapeType, "Hi there!", "Views/DiagnosticsFoo.cshtml");

        var activities = new List<Activity>();
        using var activityListener = ListenToActivities(shapeType, activities, DisplayManagementDiagnostics.ActivitySourceName);

        long renderedShapes = 0;
        var durations = new List<double>();
        using var meterListener = new MeterListener
        {
            InstrumentPublished = (instrument, listener) =>
            {
                if (instrument.Meter.Name == DisplayManagementDiagnostics.MeterName)
                {
                    listener.EnableMeasurementEvents(instrument);
                }
            },
        };
        meterListener.SetMeasurementEventCallback<long>((instrument, value, tags, state) => Interlocked.Add(ref renderedShapes, value));
        meterListener.SetMeasurementEventCallback<double>((instrument, value, tags, state) =>
        {
            foreach (var tag in tags)
            {
                if (tag.Key == "orchardcore.shape.type" && tag.Value as string == shapeType)
                {
                    lock (durations)
                    {
                        durations.Add(value);
                    }
                }
            }
        });
        meterListener.Start();

        Assert.Equal("Hi there!", await renderer.RenderAsync(new Shape(shapeType)));

        var activity = Assert.Single(activities);
        Assert.Equal($"Render shape {shapeType}", activity.DisplayName);
        Assert.Equal("Views/DiagnosticsFoo.cshtml", activity.GetTagItem("orchardcore.shape.binding"));
        Assert.True(Interlocked.Read(ref renderedShapes) >= 1);
        Assert.True(Assert.Single(durations) >= 0);
    }

    [Fact]
    public async Task RenderAsync_SlowerThanThreshold_TracesTheShapeWithItsTemplate()
    {
        var activities = await RenderTracedShapeAsync(TimeSpan.FromMilliseconds(100), OrchardCoreTelemetryConstants.ActivitySourceName);

        var activity = Assert.Single(activities);
        Assert.Equal(OrchardCoreTelemetryConstants.ActivitySourceName, activity.Source.Name);
        Assert.Equal("Views/SlowFoo.cshtml", activity.GetTagItem("orchardcore.shape.binding"));
    }

    [Fact]
    public async Task RenderAsync_FasterThanThreshold_DoesNotTraceTheShape()
    {
        Assert.Empty(await RenderTracedShapeAsync(TimeSpan.Zero, OrchardCoreTelemetryConstants.ActivitySourceName));
    }

    [Fact]
    public async Task RenderAsync_SlowAndTracedByDisplayManagement_TracesTheShapeOnce()
    {
        var activities = await RenderTracedShapeAsync(
            TimeSpan.FromMilliseconds(100),
            OrchardCoreTelemetryConstants.ActivitySourceName,
            DisplayManagementDiagnostics.ActivitySourceName);

        var activity = Assert.Single(activities);
        Assert.Equal(DisplayManagementDiagnostics.ActivitySourceName, activity.Source.Name);
    }

    private static async Task<List<Activity>> RenderTracedShapeAsync(TimeSpan renderingDuration, params string[] sourceNames)
    {
        var shapeType = $"SlowFoo{Guid.NewGuid():n}";
        using var renderer = new TestShapeRenderer().AddTemplate(
            shapeType,
            async context =>
            {
                await Task.Delay(renderingDuration);
                context.Write("Hi there!");
            },
            "Views/SlowFoo.cshtml");

        var activities = new List<Activity>();
        using var listener = ListenToActivities(shapeType, activities, sourceNames);

        await renderer.RenderAsync(new Shape(shapeType));

        return activities;
    }

    private static ActivityListener ListenToActivities(string shapeType, List<Activity> activities, params string[] sourceNames)
    {
        var listener = new ActivityListener
        {
            ShouldListenTo = source => sourceNames.Contains(source.Name),
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity =>
            {
                if (activity.GetTagItem("orchardcore.shape.type") as string == shapeType)
                {
                    lock (activities)
                    {
                        activities.Add(activity);
                    }
                }
            },
        };
        ActivitySource.AddActivityListener(listener);

        return listener;
    }

    private sealed class GreetingViewModel
    {
        public string Name { get; set; }
    }

    private sealed class TestFilter : IShapeRenderFilter
    {
        private readonly string _name;
        private readonly List<string> _calls;

        public TestFilter(string name, List<string> calls)
        {
            _name = name;
            _calls = calls;
        }

        public async ValueTask RenderAsync(Shape shape, TextWriter output, ShapeRenderNext next)
        {
            _calls.Add($"{_name} > {shape.Type}");
            await next.RenderAsync(shape, output);
            _calls.Add($"{_name} < {shape.Type}");
        }
    }

    private sealed class ReplacingFilter : IShapeRenderFilter
    {
        public ValueTask RenderAsync(Shape shape, TextWriter output, ShapeRenderNext next)
        {
            output.Write("replaced");

            return ValueTask.CompletedTask;
        }
    }
}
