using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using OrchardCore.Localization;
using OrchardCore.Localization.Data;
using OrchardCore.Localization.DataAnnotations;
using OrchardCore.Localization.PortableObject;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Provides extension methods for <see cref="IServiceCollection"/>.
/// </summary>
public static class LocalizationServiceCollectionExtensions
{
    /// <summary>
    /// Registers the services to enable localization using Portable Object files.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection"/>.</param>
    public static IServiceCollection AddPortableObjectLocalization(this IServiceCollection services)
    {
        return AddPortableObjectLocalization(services, null);
    }

    /// <summary>
    /// Registers the services to enable localization using Portable Object files.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection"/>.</param>
    /// <param name="setupAction">An action to configure the Microsoft.Extensions.Localization.LocalizationOptions.</param>
    public static IServiceCollection AddPortableObjectLocalization(this IServiceCollection services, Action<LocalizationOptions> setupAction)
    {
        services.AddSingleton<IPluralRuleProvider, DefaultPluralRuleProvider>();
        services.AddSingleton<ITranslationProvider, PoFilesTranslationsProvider>();
        services.AddSingleton<ILocalizationFileLocationProvider, ContentRootPoFileLocationProvider>();
        services.AddSingleton<ILocalizationManager, LocalizationManager>();
        services.AddSingleton<IStringLocalizerFactory, PortableObjectStringLocalizerFactory>();
        services.AddSingleton<IHtmlLocalizerFactory, PortableObjectHtmlLocalizerFactory>();
        services.TryAddTransient(typeof(IStringLocalizer<>), typeof(StringLocalizer<>));

        if (setupAction != null)
        {
            services.Configure(setupAction);
        }

        return services;
    }

    /// <summary>
    /// Localize data annotations attributes from portable object files.  
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection"/>.</param>
    public static IServiceCollection AddDataAnnotationsPortableObjectLocalization(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<IConfigureOptions<MvcOptions>, LocalizedDataAnnotationsMvcOptions>();

        return services;
    }

    /// <summary>
    /// Registers the services that translate data strings, such as the display names of content types.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection"/>.</param>
    /// <remarks>
    /// The data strings are translated with the default translations of the PO files, when
    /// <see cref="AddPortableObjectLocalization(IServiceCollection)"/> registers an <see cref="ILocalizationManager"/>,
    /// replaced by the translations of the registered <see cref="IDataTranslationProvider"/>. Unless another one is
    /// registered, before or after this call, the provider has no translations.
    /// </remarks>
    public static IServiceCollection AddDataLocalization(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton<IDataTranslationProvider, NullDataTranslationProvider>();
        services.AddTransient<DataResourceManager>();
        services.AddSingleton<IDataLocalizerFactory, DataLocalizerFactory>();

        services.AddTransient(sp =>
        {
            var dataLocalizerFactory = sp.GetService<IDataLocalizerFactory>();
            return dataLocalizerFactory.Create();
        });

        return services;
    }
}
