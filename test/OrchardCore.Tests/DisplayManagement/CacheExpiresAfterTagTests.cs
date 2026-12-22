using Fluid;
using Fluid.Ast;
using Fluid.Values;
using OrchardCore.DisplayManagement.Html;
using OrchardCore.DisplayManagement.Liquid;
using OrchardCore.DynamicCache.Liquid;
using OrchardCore.Environment.Cache;
using OrchardCore.Liquid;

namespace OrchardCore.Tests.DisplayManagement;

public class CacheExpiresAfterTagTests
{
    [Theory]
    [InlineData("01:00:00", 60)]
    [InlineData("00:15:00", 15)]
    public async Task WriteToAsync_ValidString_SetsExpiry(string input, int expectedMinutes)
    {
        var cacheContext = new CacheContext("test");
        var manager = new CacheScopeManager();
        manager.EnterScope(cacheContext);
        using var services = new ServiceCollection()
            .AddSingleton<ICacheScopeManager>(manager)
            .BuildServiceProvider();
        var context = new LiquidTemplateContext(services, TemplateOptions.Default);
        using var output = new ViewBufferTextWriterContent();

        await CacheExpiresAfterTag.WriteToAsync(new LiteralExpression(StringValue.Create(input)), output, NullEncoder.Default, context);

        Assert.Equal(TimeSpan.FromMinutes(expectedMinutes), cacheContext.ExpiresAfter);
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("invalid", false)]
    [InlineData("invalid", true)]
    public async Task WriteToAsync_InvalidString_PreservesExpiry(string input, bool hasExistingExpiry)
    {
        var cacheContext = new CacheContext("test");
        var existingExpiry = hasExistingExpiry ? TimeSpan.FromHours(2) : (TimeSpan?)null;
        if (existingExpiry.HasValue)
        {
            cacheContext.WithExpiryAfter(existingExpiry.Value);
        }

        var manager = new CacheScopeManager();
        manager.EnterScope(cacheContext);
        using var services = new ServiceCollection()
            .AddSingleton<ICacheScopeManager>(manager)
            .BuildServiceProvider();
        var context = new LiquidTemplateContext(services, TemplateOptions.Default);
        using var output = new ViewBufferTextWriterContent();

        await CacheExpiresAfterTag.WriteToAsync(new LiteralExpression(StringValue.Create(input)), output, NullEncoder.Default, context);

        Assert.Equal(existingExpiry, cacheContext.ExpiresAfter);
    }
}
