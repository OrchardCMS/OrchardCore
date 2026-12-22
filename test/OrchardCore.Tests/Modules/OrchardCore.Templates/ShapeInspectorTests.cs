using OrchardCore.DisplayManagement;
using OrchardCore.Templates.Services;
using OrchardCore.Tests.Stubs;

namespace OrchardCore.Tests.Modules.OrchardCore.Templates;

public class ShapeInspectorTests
{
    [Fact]
    public async Task Stop_RenderedShapes_ListsEachShapeBeforeItsChildrenWithAlternates()
    {
        var inspector = new ShapeInspector();
        using var renderer = CreateRenderer(inspector);

        var content = new Shape("Content") { Alternates = ["Content__BlogPost", "Content__Alias__about"] };
        content.Add(new Shape("TextField") { Alternates = ["TextField_Detail", "BlogPost__TextField"] });

        inspector.Start();
        await renderer.RenderAsync(content);
        var shapes = inspector.Stop();

        Assert.Collection(
            shapes,
            shape =>
            {
                Assert.Equal("Content", shape.Type);
                Assert.Equal(0, shape.Depth);
                Assert.Equal(["Content__Alias__about", "Content__BlogPost"], shape.Alternates);
            },
            shape =>
            {
                Assert.Equal("TextField", shape.Type);
                Assert.Equal(1, shape.Depth);
                Assert.Equal(["BlogPost__TextField", "TextField_Detail"], shape.Alternates);
            });
    }

    [Fact]
    public async Task RenderAsync_NotStarted_RecordsNothing()
    {
        var inspector = new ShapeInspector();
        using var renderer = CreateRenderer(inspector);

        await renderer.RenderAsync(new Shape("Content"));

        Assert.Empty(inspector.Stop());
    }

    private static TestShapeRenderer CreateRenderer(ShapeInspector inspector)
    {
        var renderer = new TestShapeRenderer();
        renderer.AddTemplate("Content", context => context.RenderItemsAsync());
        renderer.AddTemplate("TextField", "text");
        renderer.AddFilter(inspector);

        return renderer;
    }
}
