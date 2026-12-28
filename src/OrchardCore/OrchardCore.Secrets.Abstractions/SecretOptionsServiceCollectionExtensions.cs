using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using OrchardCore.Secrets;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Extension methods to rebuild options configured from secrets when a secret changes.
/// </summary>
public static class SecretOptionsServiceCollectionExtensions
{
    /// <summary>
    /// Rebuilds the options read through an <see cref="IOptionsMonitor{TOptions}"/> when a secret changes, so a secret
    /// that is updated, for instance when it is rotated, is used without reloading the tenant.
    /// </summary>
    /// <remarks>
    /// Register it for options that read secrets when they are configured. It has no effect when the Secrets feature is
    /// not enabled. The options are rebuilt on any secret change, as they don't declare the secrets they read.
    /// </remarks>
    /// <typeparam name="TOptions">The type of the options.</typeparam>
    /// <param name="services">The <see cref="IServiceCollection"/>.</param>
    /// <param name="name">The name of the options, such as the name of an authentication scheme, or <see langword="null"/> for the default options.</param>
    /// <returns>The <see cref="IServiceCollection"/> so that additional calls can be chained.</returns>
    public static IServiceCollection AddSecretOptionsChangeTokenSource<TOptions>(this IServiceCollection services, string name = null)
        where TOptions : class
    {
        ArgumentNullException.ThrowIfNull(services);

        if (string.IsNullOrEmpty(name))
        {
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IOptionsChangeTokenSource<TOptions>, SecretOptionsChangeTokenSource<TOptions>>());
        }
        else
        {
            services.AddSingleton<IOptionsChangeTokenSource<TOptions>>(serviceProvider => new SecretOptionsChangeTokenSource<TOptions>(serviceProvider, name));
        }

        return services;
    }
}
