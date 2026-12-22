using System.Text.Encodings.Web;
using Cysharp.Text;
using Microsoft.Extensions.Options;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Html;
using OrchardCore.Environment.Cache;

namespace OrchardCore.DynamicCache.EventHandlers;

/// <summary>
/// Caches the shapes that have a <see cref="Shape.CacheContext"/> with the <see cref="IDynamicCacheService"/>.
/// </summary>
public sealed class DynamicCacheShapeRenderFilter : IShapeRenderFilter
{
    private readonly IDynamicCacheService _dynamicCacheService;
    private readonly ICacheScopeManager _cacheScopeManager;
    private readonly HtmlEncoder _htmlEncoder;
    private readonly CacheOptions _cacheOptions;

    public DynamicCacheShapeRenderFilter(
        IDynamicCacheService dynamicCacheService,
        ICacheScopeManager cacheScopeManager,
        HtmlEncoder htmlEncoder,
        IOptions<CacheOptions> options)
    {
        _dynamicCacheService = dynamicCacheService;
        _cacheScopeManager = cacheScopeManager;
        _htmlEncoder = htmlEncoder;
        _cacheOptions = options.Value;
    }

    /// <inheritdoc />
    public ValueTask RenderAsync(Shape shape, TextWriter output, ShapeRenderNext next)
        => shape.CacheContext is { } cacheContext && _cacheOptions.Enabled
            ? RenderCachedAsync(cacheContext, shape, output, next)
            : next.RenderAsync(shape, output);

    private async ValueTask RenderCachedAsync(CacheContext cacheContext, Shape shape, TextWriter output, ShapeRenderNext next)
    {
        // The shapes rendered in the scope add their own contexts and tags to the ones of this shape.
        _cacheScopeManager.EnterScope(cacheContext);

        try
        {
            var content = await _dynamicCacheService.GetCachedValueAsync(cacheContext);

            DynamicCacheTelemetry.RecordLookup(shape.Type, found: content is not null);

            if (content is null)
            {
                content = await RenderContentAsync(cacheContext, shape, next);

                await _dynamicCacheService.SetCachedValueAsync(cacheContext, content);
            }

            output.Write(content);
        }
        finally
        {
            _cacheScopeManager.ExitScope();
        }
    }

    private async ValueTask<string> RenderContentAsync(CacheContext cacheContext, Shape shape, ShapeRenderNext next)
    {
        // The content is encoded once, when it's cached.
        using var writer = new ViewBufferTextWriterContent();

        await next.RenderAsync(shape, writer);

        using var content = new ZStringWriter();

        if (!_cacheOptions.DebugMode)
        {
            writer.WriteTo(content, _htmlEncoder);

            return content.ToString();
        }

        var debugLog = Guid.NewGuid();

        content.WriteLine();
        content.WriteLine($"<!-- START CACHED SHAPE: {cacheContext.CacheId} ({debugLog})");
        content.WriteLine($"          VARY BY: {string.Join(", ", cacheContext.Contexts)}");
        content.WriteLine($"     DEPENDENCIES: {string.Join(", ", cacheContext.Tags)}");
        content.WriteLine($"       EXPIRES ON: {cacheContext.ExpiresOn}");
        content.WriteLine($"    EXPIRES AFTER: {cacheContext.ExpiresAfter}");
        content.WriteLine($"  EXPIRES SLIDING: {cacheContext.ExpiresSliding}");
        content.WriteLine("-->");

        writer.WriteTo(content, _htmlEncoder);

        content.WriteLine();
        content.WriteLine($"<!-- END CACHED SHAPE: {cacheContext.CacheId} ({debugLog}) -->");

        return content.ToString();
    }
}
