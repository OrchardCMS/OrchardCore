using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Layout;
using OrchardCore.DisplayManagement.Theming;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Environment.Extensions;
using OrchardCore.Scripting;
using OrchardCore.Tests.DisplayManagement.Stubs;
using OrchardCore.Tests.Stubs;

namespace OrchardCore.Tests.DisplayManagement;

public class ShapeResultTests
{
    [Theory]
    [InlineData("groupOne", "gRoUpOnE")] // case insensitive check.
    [InlineData("groupOne", "groupOne")]
    [InlineData("", "")]
    [InlineData("", null)]
    [InlineData(null, "")]
    [InlineData(null, null)]
    public async Task Shape_CalledReturnShapeWhenGroupIsMatched_Succeeds(string groupId, string renderingGroupId)
    {
        var serviceProvider = GetServiceProvider(new GroupDisplayDriverStub(groupId));

        var displayManager = serviceProvider.GetRequiredService<IDisplayManager<GroupModel>>();
        var model = new GroupModel();

        var shape = await displayManager.BuildEditorAsync(model, updater: null, isNew: false, groupId: renderingGroupId);

        var testZone = shape.GetZone(GroupDisplayDriverStub.ZoneName);

        Assert.NotNull(testZone);

        Assert.Same(model, testZone.Items[0].Model);
    }

    [Theory]
    [InlineData("groupOne", "groupTwo")]
    [InlineData("", "groupTwo")]
    [InlineData(null, "groupTwo")]
    [InlineData("groupOne", "")]
    [InlineData("groupOne", null)]
    public async Task Shape_CalledReturnNullWhenIncorrectGroupIsSpecified_Succeeds(string groupId, string renderingGroupId)
    {
        var serviceProvider = GetServiceProvider(new GroupDisplayDriverStub(groupId));

        var displayManager = serviceProvider.GetRequiredService<IDisplayManager<GroupModel>>();
        var model = new GroupModel();

        var shape = await displayManager.BuildEditorAsync(model, updater: null, isNew: false, groupId: renderingGroupId);

        var testZone = shape.GetZone(GroupDisplayDriverStub.ZoneName);

        Assert.Null(testZone);
    }

    [Fact]
    public async Task Shape_WhenRenderPredicateReturnsFalse_DoesNotRenderShape()
    {
        var serviceProvider = GetServiceProvider(new RenderPredicateDisplayDriverStub(canRender: false));

        var displayManager = serviceProvider.GetRequiredService<IDisplayManager<GroupModel>>();
        var model = new GroupModel();

        var shape = await displayManager.BuildEditorAsync(model, updater: null, isNew: false);

        var testZone = shape.GetZone(GroupDisplayDriverStub.ZoneName);

        Assert.Null(testZone);
    }

    [Fact]
    public async Task Shape_WhenTypedRenderPredicateReturnsTrue_RendersShape()
    {
        var serviceProvider = GetServiceProvider(new TypedRenderPredicateDisplayDriverStub(canRender: true));

        var displayManager = serviceProvider.GetRequiredService<IDisplayManager<GroupModel>>();
        var model = new GroupModel();

        var shape = await displayManager.BuildEditorAsync(model, updater: null, isNew: false);

        var testZone = shape.GetZone(GroupDisplayDriverStub.ZoneName);

        Assert.NotNull(testZone);
        Assert.IsType<GroupModel>(testZone.Items[0].Model);
    }

    [Fact]
    public async Task Shape_WhenObjectStateRenderPredicateReturnsTrue_RendersShape()
    {
        var serviceProvider = GetServiceProvider(new ObjectStateRenderPredicateDisplayDriverStub(canRender: true));

        var displayManager = serviceProvider.GetRequiredService<IDisplayManager<GroupModel>>();
        var model = new GroupModel();

        var shape = await displayManager.BuildEditorAsync(model, updater: null, isNew: false);

        var testZone = shape.GetZone(GroupDisplayDriverStub.ZoneName);

        Assert.NotNull(testZone);
        Assert.IsType<GroupModel>(testZone.Items[0].Model);
    }

    [Fact]
    public async Task ApplyAsync_DisplayingHandlers_RunWhenTheShapeIsRendered()
    {
        var serviceProvider = GetServiceProvider(new InitializeDisplayDriverStub());

        var displayManager = serviceProvider.GetRequiredService<IDisplayManager<GroupModel>>();
        var editor = await displayManager.BuildEditorAsync(new GroupModel(), updater: null, isNew: false, groupId: "", htmlPrefix: "Outer");
        var shape = Assert.Single(editor.GetZone(GroupDisplayDriverStub.ZoneName).Items);

        Assert.Equal("test", shape.Type);
        Assert.Equal("Outer.GroupModel", shape.Prefix);
        Assert.Equal("initialized", shape.GetModel<GroupModel>().Value);
        Assert.Empty(shape.Alternates);

        using var renderer = new TestShapeRenderer()
            .AddTemplate("test", "default")
            .AddTemplate("test__sync", "sync")
            .AddTemplate("test__async", context =>
            {
                context.Write(context.GetModel<GroupModel>().Value);

                return ValueTask.CompletedTask;
            });

        // The asynchronous handlers are awaited before the template is selected.
        Assert.Equal("initialized, sync, async", await renderer.RenderAsync(shape));
        Assert.Equal(["test__sync", "test__async"], shape.Alternates);
    }

    [Fact]
    public async Task ApplyAsync_FactoryResult_HasThePrefixOfTheDriver()
    {
        var serviceProvider = GetServiceProvider(new FactoryDisplayDriverStub());

        var displayManager = serviceProvider.GetRequiredService<IDisplayManager<GroupModel>>();
        var editor = await displayManager.BuildEditorAsync(new GroupModel(), updater: null, isNew: false);
        var shape = Assert.Single(editor.GetZone(GroupDisplayDriverStub.ZoneName).Items);

        Assert.Equal("CustomType", shape.Type);
        Assert.Equal(nameof(GroupModel), shape.Prefix);
    }

    private sealed class RenderPredicateDisplayDriverStub : DisplayDriver<GroupModel>
    {
        private readonly bool _canRender;

        public RenderPredicateDisplayDriverStub(bool canRender)
        {
            _canRender = canRender;
        }

        public override IDisplayResult Edit(GroupModel model, BuildEditorContext context)
            => View("test", model)
                .Location(GroupDisplayDriverStub.ZoneName)
                .RenderWhen(() => Task.FromResult(_canRender));
    }

    private sealed class TypedRenderPredicateDisplayDriverStub : DisplayDriver<GroupModel>
    {
        private readonly bool _canRender;

        public TypedRenderPredicateDisplayDriverStub(bool canRender)
        {
            _canRender = canRender;
        }

        public override IDisplayResult Edit(GroupModel model, BuildEditorContext context)
            => View("test", model)
                .Location(GroupDisplayDriverStub.ZoneName)
                .RenderWhen(static canRender => Task.FromResult(canRender), _canRender);
    }

    private sealed class ObjectStateRenderPredicateDisplayDriverStub : DisplayDriver<GroupModel>
    {
        private readonly bool _canRender;

        public ObjectStateRenderPredicateDisplayDriverStub(bool canRender)
        {
            _canRender = canRender;
        }

        public override IDisplayResult Edit(GroupModel model, BuildEditorContext context)
            => View("test", model)
                .Location(GroupDisplayDriverStub.ZoneName)
                .RenderWhen(static state => Task.FromResult((bool)state!), _canRender);
    }

    private sealed class InitializeDisplayDriverStub : DisplayDriver<GroupModel>
    {
        public override IDisplayResult Edit(GroupModel model, BuildEditorContext context)
            => Initialize<GroupModel>("test", async viewModel =>
                {
                    await Task.Yield();
                    viewModel.Value = "initialized";
                })
                .Location(GroupDisplayDriverStub.ZoneName)
                .Displaying(shape =>
                {
                    shape.AddAlternate("test__sync");
                    shape.GetModel<GroupModel>().Value += ", sync";
                })
                .Displaying(async shape =>
                {
                    await Task.Yield();
                    shape.AddAlternate("test__async");
                    shape.GetModel<GroupModel>().Value += ", async";
                });
    }

    private sealed class FactoryDisplayDriverStub : DisplayDriver<GroupModel>
    {
        public override IDisplayResult Edit(GroupModel model, BuildEditorContext context)
            => Factory("test", () => new Shape("CustomType")).Location(GroupDisplayDriverStub.ZoneName);
    }

    private static ServiceProvider GetServiceProvider(IDisplayDriver<GroupModel> driver)
    {
        var serviceCollection = new ServiceCollection();

        serviceCollection.AddScripting()
            .AddLogging()
            .AddScoped<IThemeManager, ThemeManager>()
            .AddScoped<IExtensionManager, StubExtensionManager>()
            .AddScoped<IShapeTableManager, TestShapeTableManager>()
            .AddScoped<ILayoutAccessor, LayoutAccessor>()
            .AddScoped(sp => driver)
            .AddScoped(typeof(IDisplayManager<>), typeof(DisplayManager<>));

        var shapeTable = new ShapeTable
        (
            new Dictionary<string, ShapeDescriptor>(StringComparer.OrdinalIgnoreCase),
            new Dictionary<string, ShapeBinding>(StringComparer.OrdinalIgnoreCase)
        );

        serviceCollection.AddSingleton(shapeTable);

        return serviceCollection.BuildServiceProvider();
    }
}
