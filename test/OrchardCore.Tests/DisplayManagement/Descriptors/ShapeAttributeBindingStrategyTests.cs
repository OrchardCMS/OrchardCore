using Microsoft.AspNetCore.Html;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Descriptors.ShapeAttributeStrategy;
using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Tests.Stubs;

namespace OrchardCore.Tests.DisplayManagement.Descriptors;

public class ShapeAttributeBindingStrategyTests
{
    [Fact]
    public async Task DiscoverAsync_InstanceMethod_RendersWithTheProviderOfTheScope()
    {
        using var renderer = await CreateRendererAsync(
            new GreetingShapes("discovered"),
            services => services.AddScoped(_ => new GreetingShapes("scoped")));

        Assert.Equal("scoped: World", await renderer.RenderAsync(new Shape("Greeting", "World")));
    }

    [Fact]
    public async Task DiscoverAsync_StaticMethod_DoesNotResolveTheProvider()
    {
        // The provider isn't registered in the services of the renderer.
        using var renderer = await CreateRendererAsync(new GreetingShapes("discovered"));

        Assert.Equal("<span>static</span>", await renderer.RenderAsync(new Shape("StaticShape")));
        await Assert.ThrowsAsync<InvalidOperationException>(() => renderer.RenderAsync(new Shape("Greeting", "World")));
    }

    [Fact]
    public async Task DiscoverAsync_ShapeTypeOfTheAttribute_IsUsedInsteadOfTheMethodName()
    {
        using var renderer = await CreateRendererAsync(new GreetingShapes("discovered"));

        Assert.Equal("renamed", await renderer.RenderAsync(new Shape("Greeting__Renamed")));
        await Assert.ThrowsAsync<InvalidOperationException>(() => renderer.RenderAsync(new Shape(nameof(GreetingShapes.Renamed))));
    }

    [Fact]
    public async Task DiscoverAsync_OtherSignature_ThrowsWithTheExpectedOne()
    {
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => CreateRendererAsync(new InvalidShapes()));

        Assert.Contains($"{typeof(InvalidShapes).FullName}.{nameof(InvalidShapes.Invalid)}", exception.Message);
        Assert.Contains($"ValueTask {nameof(InvalidShapes.Invalid)}(ShapeRenderContext context)", exception.Message);
    }

    private static async Task<TestShapeRenderer> CreateRendererAsync(IShapeAttributeProvider provider, Action<IServiceCollection> configure = null)
    {
        var feature = Mock.Of<IFeatureInfo>();
        var typeFeatureProvider = new Mock<ITypeFeatureProvider>();
        typeFeatureProvider.Setup(x => x.GetFeaturesForDependency(It.IsAny<Type>())).Returns([feature]);

        var builder = new ShapeTableBuilder(feature);
        await new ShapeAttributeBindingStrategy(typeFeatureProvider.Object, [provider]).DiscoverAsync(builder);

        var services = new ServiceCollection();
        configure?.Invoke(services);

        var renderer = new TestShapeRenderer { Services = services.BuildServiceProvider() };

        foreach (var alteration in builder.BuildAlterations())
        {
            var descriptor = new ShapeDescriptor { ShapeType = alteration.ShapeType };
            alteration.Alter(descriptor);

            foreach (var (name, binding) in descriptor.Bindings)
            {
                renderer.AddTemplate(name, binding.RenderAsync, binding.BindingSource);
            }
        }

        return renderer;
    }

    private sealed class GreetingShapes : IShapeAttributeProvider
    {
        private readonly string _greeting;

        public GreetingShapes(string greeting)
        {
            _greeting = greeting;
        }

        [Shape]
        public ValueTask Greeting(ShapeRenderContext context) => WriteAsync(context, $"{_greeting}: {context.GetModel<string>()}");

        [Shape]
        public static ValueTask StaticShape(ShapeRenderContext context) => WriteAsync(context, "<span>static</span>");

        [Shape("Greeting__Renamed")]
        public static ValueTask Renamed(ShapeRenderContext context) => WriteAsync(context, "renamed");

        private static ValueTask WriteAsync(ShapeRenderContext context, string html)
        {
            context.Write(new HtmlString(html));

            return ValueTask.CompletedTask;
        }
    }

    private sealed class InvalidShapes : IShapeAttributeProvider
    {
        [Shape]
        public static string Invalid(string name) => name;
    }
}
