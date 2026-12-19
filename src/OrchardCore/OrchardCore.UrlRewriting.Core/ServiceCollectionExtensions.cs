using Microsoft.Extensions.DependencyInjection;

namespace OrchardCore.UrlRewriting;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddRewriteRuleSource<TSource>(this IServiceCollection services, string sourceName)
        where TSource : class, IUrlRewriteRuleSource
    {
        ArgumentException.ThrowIfNullOrEmpty(sourceName);

        services.Configure<UrlRewriteRuleSourceOptions>(options => options.TryAddSource<TSource>(sourceName));

        services.AddSingleton<TSource>();
        services.AddKeyedSingleton(typeof(IUrlRewriteRuleSource), sourceName, (sp, key) => sp.GetRequiredService<TSource>());

        return services;
    }
}
