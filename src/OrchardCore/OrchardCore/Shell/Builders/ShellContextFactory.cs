using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Shell.Descriptor;
using OrchardCore.Environment.Shell.Descriptor.Models;
using OrchardCore.Telemetry;

namespace OrchardCore.Environment.Shell.Builders;

public class ShellContextFactory : IShellContextFactory
{
    private readonly ICompositionStrategy _compositionStrategy;
    private readonly IShellContainerFactory _shellContainerFactory;
    private readonly IEnumerable<ShellFeature> _shellFeatures;
    private readonly IExtensionManager _extensionManager;
    private readonly ILogger _logger;

    public ShellContextFactory(
        ICompositionStrategy compositionStrategy,
        IShellContainerFactory shellContainerFactory,
        IEnumerable<ShellFeature> shellFeatures,
        IExtensionManager extensionManager,
        ILogger<ShellContextFactory> logger)
    {
        _compositionStrategy = compositionStrategy;
        _shellContainerFactory = shellContainerFactory;
        _shellFeatures = shellFeatures;
        _extensionManager = extensionManager;
        _logger = logger;
    }

    Task<ShellContext> IShellContextFactory.CreateShellContextAsync(ShellSettings settings)
    {
        return MeasureAsync(settings, CreateShellContextInternalAsync);
    }

    private async Task<ShellContext> CreateShellContextInternalAsync(ShellSettings settings)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Creating shell context for tenant '{TenantName}'", settings.Name);
        }

        var describedContext = await CreateDescribedContextAsync(settings, new ShellDescriptor());

        ShellDescriptor currentDescriptor = null;
        await (await describedContext.CreateScopeAsync()).UsingServiceScopeAsync(async scope =>
        {
            var shellDescriptorManager = scope.ServiceProvider.GetService<IShellDescriptorManager>();
            currentDescriptor = await shellDescriptorManager.GetShellDescriptorAsync();
        });

        if (currentDescriptor is not null)
        {
            // Mark as using shared setting that should not be disposed.
            await describedContext.WithSharedSettings().DisposeAsync();
            return await CreateDescribedContextAsync(settings, currentDescriptor);
        }

        return describedContext;
    }

    Task<ShellContext> IShellContextFactory.CreateSetupContextAsync(ShellSettings settings)
    {
        return MeasureAsync(settings, CreateSetupContextInternalAsync);
    }

    private Task<ShellContext> CreateSetupContextInternalAsync(ShellSettings settings)
    {
        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("No shell settings available. Creating shell context for setup");
        }

        var descriptor = MinimumShellDescriptor(settings);

        return CreateDescribedContextAsync(settings, descriptor);
    }

    public async Task<ShellContext> CreateDescribedContextAsync(ShellSettings settings, ShellDescriptor shellDescriptor)
    {
        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("Creating described context for tenant '{TenantName}'", settings.Name);
        }

        // Prevent settings from being disposed when an intermediate container is disposed.
        Interlocked.Increment(ref settings._shellCreating);
        try
        {
            await settings.EnsureConfigurationAsync();

            var blueprint = await _compositionStrategy.ComposeAsync(settings, shellDescriptor);
            var provider = await _shellContainerFactory.CreateContainerAsync(settings, blueprint);

            var options = provider.GetRequiredService<IOptions<ShellContainerOptions>>().Value;

            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Invoking shell container initializers described context for tenant '{TenantName}'. There are a total of '{TotalInitializers}' initializers to invoke", settings.Name, options.Initializers.Count);
            }

            foreach (var initializeAsync in options.Initializers)
            {
                await initializeAsync(provider);
            }

            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Done creating described context for tenant '{TenantName}'", settings.Name);
            }

            return new ShellContext
            {
                Settings = settings,
                Blueprint = blueprint,
                ServiceProvider = provider,
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while creating described context for tenant '{TenantName}'", settings.Name);

            throw;
        }
        finally
        {
            Interlocked.Decrement(ref settings._shellCreating);
        }
    }

    /// <summary>
    /// Traces and measures the build of the service container of a tenant.
    /// </summary>
    private static async Task<ShellContext> MeasureAsync(ShellSettings settings, Func<ShellSettings, Task<ShellContext>> createAsync)
    {
        ShellContext context = null;

        await OrchardCoreTelemetry.MeasureTenantOperationAsync(
            "Build tenant container",
            OrchardCoreTelemetry.TenantContainerDuration,
            settings.Name,
            async () => context = await createAsync(settings));

        return context;
    }

    /// <summary>
    /// The minimum shell descriptor is used to bootstrap the first container that will be used
    /// to call all module IStartup implementation. It's composed of module names that reference
    /// core components necessary for the desired scenario.
    /// </summary>
    /// <returns></returns>
    private ShellDescriptor MinimumShellDescriptor(ShellSettings settings)
    {
        // Load default features from the list of registered ShellFeature instances in the DI.
        var features = _shellFeatures;

        // A setup feature allowed on the default tenant only, e.g. one providing the setup recipes of the default
        // tenant, is not part of the setup shell of the other tenants.
        if (!settings.IsDefaultShell())
        {
            var defaultTenantOnlyFeatureIds = _extensionManager.GetFeatures()
                .Where(feature => feature.DefaultTenantOnly)
                .Select(feature => feature.Id)
                .ToHashSet();

            features = features.Where(feature => !defaultTenantOnlyFeatureIds.Contains(feature.Id));
        }

        return new ShellDescriptor
        {
            SerialNumber = -1,
            Features = [.. features],
        };
    }
}
