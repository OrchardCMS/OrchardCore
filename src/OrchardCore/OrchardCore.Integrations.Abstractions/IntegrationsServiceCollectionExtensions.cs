using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Localization;
using OrchardCore.Integrations;
using OrchardCore.Integrations.Models;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Provides extension methods to register types of integrations and integration handlers.
/// </summary>
public static class IntegrationsServiceCollectionExtensions
{
    /// <summary>
    /// Exposes a type of integrations, so that the providers of this type are listed on the Integrations page.
    /// </summary>
    /// <typeparam name="TLocalizer">The type whose localizer translates the display name and the description.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="name">The technical name of the type, e.g. <c>Email</c>.</param>
    /// <param name="configure">An action configuring the type with a localizer.</param>
    public static IServiceCollection AddIntegrationType<TLocalizer>(
        this IServiceCollection services,
        string name,
        Action<IntegrationTypeEntry, IStringLocalizer> configure)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(configure);

        services
            .AddOptions<IntegrationOptions>()
            .Configure<IStringLocalizer<TLocalizer>>((options, S) => options.AddType(name, entry => configure(entry, S)));

        return services;
    }

    /// <summary>
    /// Registers a handler of the events of the life cycle of integrations.
    /// </summary>
    /// <typeparam name="THandler">The type of the handler.</typeparam>
    /// <param name="services">The service collection.</param>
    public static IServiceCollection AddIntegrationHandler<THandler>(this IServiceCollection services)
        where THandler : class, IIntegrationHandler
    {
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IIntegrationHandler, THandler>());

        return services;
    }
}
