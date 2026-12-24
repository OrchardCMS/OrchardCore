using Microsoft.Extensions.DependencyInjection;

namespace OrchardCore.UrlRewriting;

public static class UrlRewriteServiceProviderExtensions
{
    /// <summary>
    /// Gets the rule source registered with <c>services.AddRewriteRuleSource&lt;TSource&gt;(name)</c>, or <see langword="null"/>
    /// if there is none with that name. <see cref="IUrlRewriteRuleSource"/> has static abstract members, so C# doesn't accept
    /// it as the type argument of <c>GetKeyedService&lt;T&gt;()</c>.
    /// </summary>
    /// <param name="serviceProvider">The service provider.</param>
    /// <param name="sourceName">The technical name of the rule source.</param>
    /// <returns>The rule source, or <see langword="null"/>.</returns>
    public static IUrlRewriteRuleSource GetKeyedRewriteRuleSource(this IServiceProvider serviceProvider, string sourceName)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);

        return (IUrlRewriteRuleSource)serviceProvider.GetKeyedService(typeof(IUrlRewriteRuleSource), sourceName);
    }
}
