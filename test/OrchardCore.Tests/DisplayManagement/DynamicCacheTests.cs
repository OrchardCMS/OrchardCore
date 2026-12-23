using Microsoft.Extensions.Caching.Distributed;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.DynamicCache;
using OrchardCore.DynamicCache.EventHandlers;
using OrchardCore.DynamicCache.Services;
using OrchardCore.Environment.Cache;
using OrchardCore.Tests.Stubs;

namespace OrchardCore.Tests.DisplayManagement;

public sealed class DynamicCacheTests : IAsyncDisposable
{
    private readonly ServiceProvider _serviceProvider;
    private readonly TestShapeRenderer _renderer;

    public DynamicCacheTests()
    {
        _serviceProvider = new ServiceCollection()
            .AddLogging()
            .AddWebEncoders()
            .AddOptions()
            .AddScoped<IDynamicCacheService, DefaultDynamicCacheService>()
            .AddScoped<ITagRemovedEventHandler>(sp => sp.GetRequiredService<IDynamicCacheService>())
            .AddScoped<DynamicCacheShapeRenderFilter>()
            .AddSingleton<IDynamicCache, DefaultDynamicCache>()
            .AddScoped<ITagCache, DefaultTagCache>()
            .AddScoped<ICacheContextManager, CacheContextManager>()
            .AddScoped<ICacheScopeManager, CacheScopeManager>()
            .AddSingleton<IMemoryCache, MemoryCache>()
            // It owns a MemoryCache instance.
            .AddSingleton<IDistributedCache, MemoryDistributedCache>()
            .BuildServiceProvider();

        _renderer = new TestShapeRenderer { Services = _serviceProvider }
            .AddFilter(_serviceProvider.GetRequiredService<DynamicCacheShapeRenderFilter>());
    }

    public ValueTask DisposeAsync()
    {
        _renderer.Dispose();

        return _serviceProvider.DisposeAsync();
    }

    [Fact]
    public async Task RenderAsync_CachedDriverResult_RendersItOnceUntilItsTagIsRemoved()
    {
        var initialized = 0;
        var displaying = 0;
        var rendered = 0;

        _renderer.AddTemplate("Counter", context =>
        {
            rendered++;
            context.Write($"<{context.GetModel<CounterViewModel>().Count}>");

            return ValueTask.CompletedTask;
        });

        Assert.Equal("&lt;1&gt;", await RenderResultAsync());
        Assert.Equal(1, initialized);
        Assert.Equal(1, displaying);
        Assert.Equal(1, rendered);

        // The model is initialized for each request, which can be needed by the key of the cache, unlike the handlers.
        Assert.Equal("&lt;1&gt;", await RenderResultAsync());
        Assert.Equal(2, initialized);
        Assert.Equal(1, displaying);
        Assert.Equal(1, rendered);

        await RemoveTagAsync("mytag");

        Assert.Equal("&lt;3&gt;", await RenderResultAsync());
        Assert.Equal(3, initialized);
        Assert.Equal(2, displaying);
        Assert.Equal(2, rendered);

        async Task<string> RenderResultAsync()
        {
            var driver = new CounterDisplayDriver(model => model.Count = ++initialized, () => displaying++);
            var shape = new Shape("Content");
            var context = new BuildDisplayContext(shape, OrchardCoreConstants.DisplayType.Detail, "", null, null);

            await driver.Display(new object(), context).ApplyAsync(context);

            return await _renderer.RenderAsync(Assert.Single(shape.GetZone("Content").Items));
        }
    }

    [Fact]
    public async Task RenderAsync_AlternatesAndWrappers_AreCachedWithTheShape()
    {
        var rendered = 0;

        _renderer
            .AddTemplate("Foo", "foo")
            .AddTemplate("Foo__Alternate", "alternate")
            .AddTemplate("Wrapper", async context =>
            {
                rendered++;
                context.Write("[");
                await context.RenderChildContentAsync();
                context.Write("]");
            });

        for (var i = 0; i < 3; i++)
        {
            var shape = new Shape("Foo").AddAlternate("Foo__Alternate").AddWrapper("Wrapper");
            shape.Cache("foo").WithExpiryAfter(TimeSpan.FromMinutes(1));

            Assert.Equal("[alternate]", await _renderer.RenderAsync(shape));
        }

        Assert.Equal(1, rendered);
    }

    [Fact]
    public async Task RenderAsync_OtherCacheId_RendersTheShapeAgain()
    {
        var rendered = 0;

        _renderer.AddTemplate("Foo", context =>
        {
            context.Write($"{++rendered} {context.GetModel<string>()}");

            return ValueTask.CompletedTask;
        });

        Assert.Equal("1 a", await RenderAsync("a"));
        Assert.Equal("2 b", await RenderAsync("b"));
        Assert.Equal("1 a", await RenderAsync("a"));

        Task<string> RenderAsync(string id)
        {
            var shape = new Shape("Foo", id);
            shape.Cache(id).WithExpiryAfter(TimeSpan.FromMinutes(1));

            return _renderer.RenderAsync(shape);
        }
    }

    [Fact]
    public async Task RenderAsync_ShapeRenderedAsAnotherType_CachesTheResultOnce()
    {
        var outer = 0;
        var inner = 0;

        _renderer
            .AddTemplate("Outer", context =>
            {
                outer++;

                return context.RenderAsync(context.Shape.WithType("Inner"));
            })
            .AddTemplate("Inner", context =>
            {
                context.Write($"{++inner}");

                return ValueTask.CompletedTask;
            });

        Assert.Equal("1", await RenderAsync());
        Assert.Equal("1", await RenderAsync());

        await RemoveTagAsync("mytag");

        Assert.Equal("2", await RenderAsync());
        Assert.Equal("2", await RenderAsync());
        Assert.Equal(2, outer);
        Assert.Equal(2, inner);

        Task<string> RenderAsync()
        {
            var shape = new Shape("Outer");
            shape.Cache("outer").WithExpiryAfter(TimeSpan.FromMinutes(1)).AddTag("mytag");

            return _renderer.RenderAsync(shape);
        }
    }

    [Fact]
    public async Task RenderAsync_NestedCachedShapes_AreInvalidatedWithTheirOwnTags()
    {
        var outer = 0;
        var inner = 0;

        _renderer
            .AddTemplate("Outer", async context =>
            {
                context.Write($"{++outer}:");
                var shape = new Shape("Inner");
                shape.Cache("inner").WithExpiryAfter(TimeSpan.FromMinutes(1)).AddTag("inner-tag");

                await context.RenderAsync(shape);
            })
            .AddTemplate("Inner", context =>
            {
                context.Write($"{++inner}");

                return ValueTask.CompletedTask;
            });

        Assert.Equal("1:1", await RenderAsync());
        Assert.Equal("1:1", await RenderAsync());

        // The inner shape is still cached.
        await RemoveTagAsync("outer-tag");

        Assert.Equal("2:1", await RenderAsync());

        // The outer shape holds the inner one, so it has its tags too.
        await RemoveTagAsync("inner-tag");

        Assert.Equal("3:2", await RenderAsync());
        Assert.Equal("3:2", await RenderAsync());

        Task<string> RenderAsync()
        {
            var shape = new Shape("Outer");
            shape.Cache("outer").WithExpiryAfter(TimeSpan.FromMinutes(1)).AddTag("outer-tag");

            return _renderer.RenderAsync(shape);
        }
    }

    [Fact]
    public async Task RenderAsync_RenderingFails_DoesNotCacheTheShape()
    {
        var fail = true;

        _renderer.AddTemplate("Foo", context =>
        {
            context.Write("partial");

            return fail ? throw new InvalidOperationException("Failed.") : ValueTask.CompletedTask;
        });

        await Assert.ThrowsAsync<InvalidOperationException>(RenderAsync);

        fail = false;

        Assert.Equal("partial", await RenderAsync());

        Task<string> RenderAsync()
        {
            var shape = new Shape("Foo");
            shape.Cache("foo").WithExpiryAfter(TimeSpan.FromMinutes(1));

            return _renderer.RenderAsync(shape);
        }
    }

    private Task RemoveTagAsync(string tag) => _serviceProvider.GetRequiredService<ITagCache>().RemoveTagAsync(tag);

    private sealed class CounterViewModel
    {
        public int Count { get; set; }
    }

    private sealed class CounterDisplayDriver : DisplayDriver<object>
    {
        private readonly Action<CounterViewModel> _initialize;
        private readonly Action _displaying;

        public CounterDisplayDriver(Action<CounterViewModel> initialize, Action displaying)
        {
            _initialize = initialize;
            _displaying = displaying;
        }

        public override IDisplayResult Display(object model, BuildDisplayContext context)
            => Initialize("Counter", _initialize)
                .Location("Content")
                .Displaying(_ => _displaying())
                .Cache("counter", cache => cache.WithExpiryAfter(TimeSpan.FromMinutes(1)).AddTag("mytag"));
    }
}
