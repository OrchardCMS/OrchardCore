using OrchardCore.DisplayManagement;
using OrchardCore.MiniProfiler;
using OrchardCore.Tests.Stubs;
using StackExchange.Profiling.Internal;

namespace OrchardCore.Tests.Modules.OrchardCore.MiniProfiler;

public class ShapeStepTests
{
    [Fact]
    public async Task RenderAsync_DeeplyNestedShapes_KeepsTheProfileSerializable()
    {
        var profiler = StackExchange.Profiling.MiniProfiler.StartNew("Nested shapes");

        using var renderer = new TestShapeRenderer();
        renderer.AddFilter(new ShapeStep());

        // A full admin page nests shapes deeper than System.Text.Json's default limit of 64 allows for timings.
        Shape shape = null;

        for (var i = 39; i >= 0; i--)
        {
            var parent = new Shape($"Shape{i}");

            if (shape is not null)
            {
                parent.Add(shape);
            }

            renderer.AddTemplate(parent.Type, context => context.RenderItemsAsync());
            shape = parent;
        }

        await renderer.RenderAsync(shape);
        await profiler.StopAsync();

        var json = profiler.ToJson();

        Assert.Contains("Shape: Shape0", json);
        Assert.DoesNotContain("Shape: Shape39", json);
    }
}
