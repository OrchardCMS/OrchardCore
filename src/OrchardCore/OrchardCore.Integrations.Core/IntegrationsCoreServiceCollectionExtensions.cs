using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Localization;
using OrchardCore.Integrations;
using OrchardCore.Integrations.Handlers;
using OrchardCore.Integrations.Services;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Provides extension methods to register the services of the Integrations feature.
/// </summary>
public static class IntegrationsCoreServiceCollectionExtensions
{
    /// <summary>
    /// Registers the services that store and manage integrations and integration providers.
    /// </summary>
    /// <param name="services">The service collection.</param>
    public static IServiceCollection AddIntegrationServices(this IServiceCollection services)
    {
        services.TryAddSingleton<IntegrationConfigurationReader>();
        services.TryAddSingleton<IIntegrationStore, DefaultIntegrationStore>();
        services.TryAddScoped<IIntegrationManager, DefaultIntegrationManager>();
        services.TryAddScoped<IIntegrationProviderManager, DefaultIntegrationProviderManager>();
        services.AddIntegrationHandler<DefaultIntegrationHandler>();
        services.AddIntegrationHandler<SingleInstanceIntegrationHandler>();

        return services;
    }

    /// <summary>
    /// Describes a credential kept in the settings of the integrations of a provider, so that the Secrets feature
    /// can offer to move it to a secret.
    /// </summary>
    /// <typeparam name="TLocalizer">The type whose localizer translates the name of the credential.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">An action describing the credential with a localizer.</param>
    public static IServiceCollection AddIntegrationCredential<TLocalizer>(
        this IServiceCollection services,
        Action<IntegrationCredential, IStringLocalizer> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        services
            .AddOptions<IntegrationCredentialOptions>()
            .Configure<IStringLocalizer<TLocalizer>>((options, S) =>
            {
                var credential = new IntegrationCredential();
                configure(credential, S);
                options.Credentials.Add(credential);
            });

        return services;
    }
}
