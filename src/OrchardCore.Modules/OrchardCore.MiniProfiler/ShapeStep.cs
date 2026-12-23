using OrchardCore.DisplayManagement;
using StackExchange.Profiling;

namespace OrchardCore.MiniProfiler;

/// <summary>
/// Times the rendering of each shape.
/// </summary>
public sealed class ShapeStep : IShapeRenderFilter
{
    // MiniProfiler serializes its results with System.Text.Json, which throws past 64 levels of nesting, and every
    // timing adds two. Shapes deeper than this are not timed on their own; their time stays in the closest timed parent.
    private const int MaxTimingDepth = 20;

    public ValueTask RenderAsync(Shape shape, TextWriter output, ShapeRenderNext next)
    {
        var profiler = StackExchange.Profiling.MiniProfiler.Current;

        return profiler is null || profiler.Head?.Depth >= MaxTimingDepth
            ? next.RenderAsync(shape, output)
            : RenderWithTimingAsync(profiler, shape, output, next);
    }

    private static async ValueTask RenderWithTimingAsync(StackExchange.Profiling.MiniProfiler profiler, Shape shape, TextWriter output, ShapeRenderNext next)
    {
        using var timing = profiler.Step($"Shape: {shape.Type}");

        await next.RenderAsync(shape, output);
    }
}
