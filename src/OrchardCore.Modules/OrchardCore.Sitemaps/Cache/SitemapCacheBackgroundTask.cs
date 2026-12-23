using Microsoft.Extensions.DependencyInjection;
using OrchardCore.BackgroundTasks;
using OrchardCore.Localization;
using OrchardCore.Sitemaps.Services;

namespace OrchardCore.Sitemaps.Cache;

[BackgroundTask(
    Schedule = "*/5 * * * *",
    Description = "Cleans up sitemap cache files.")]
public sealed class SitemapCacheBackgroundTask : IBackgroundTask
{
    public static LocalizationSource Title { get; } = LocalizationSource.Create<SitemapCacheBackgroundTask>("Sitemap Cache Cleaner");

    public async Task DoWorkAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        var sitemapManager = serviceProvider.GetRequiredService<ISitemapManager>();
        var sitemapCacheProvider = serviceProvider.GetRequiredService<ISitemapCacheProvider>();

        var sitemaps = await sitemapManager.GetSitemapsAsync();
        await sitemapCacheProvider.CleanSitemapCacheAsync(sitemaps.Select(s => s.CacheFileName));
    }
}
