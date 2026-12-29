using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Shell.Descriptor;
using OrchardCore.Environment.Shell.Descriptor.Models;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Modules;

namespace OrchardCore.Environment.Shell;

public class ShellDescriptorFeaturesManager : IShellDescriptorFeaturesManager
{
    private readonly IExtensionManager _extensionManager;
    private readonly IEnumerable<ShellFeature> _alwaysEnabledFeatures;
    private readonly IShellDescriptorManager _shellDescriptorManager;
    private readonly ILogger _logger;

    public ShellDescriptorFeaturesManager(
        IExtensionManager extensionManager,
        IEnumerable<ShellFeature> shellFeatures,
        IShellDescriptorManager shellDescriptorManager,
        ILogger<ShellFeaturesManager> logger)
    {
        _extensionManager = extensionManager;
        _alwaysEnabledFeatures = shellFeatures.Where(f => f.AlwaysEnabled).ToArray();
        _shellDescriptorManager = shellDescriptorManager;
        _logger = logger;
    }

    public async Task<(IEnumerable<IFeatureInfo>, IEnumerable<IFeatureInfo>)> UpdateFeaturesAsync(ShellDescriptor shellDescriptor,
        IEnumerable<IFeatureInfo> featuresToDisable, IEnumerable<IFeatureInfo> featuresToEnable, bool force)
    {
        var featureEventHandlers = ShellScope.Services.GetServices<IFeatureEventHandler>();

        var enabledFeatures = _extensionManager.GetFeatures()
            .Where(feature => shellDescriptor.Features.Any(shellFeature => shellFeature.Id == feature.Id))
            .ToArray();

        var enabledFeatureIds = enabledFeatures
            .Select(feature => feature.Id)
            .ToHashSet();

        var installedFeatureIds = enabledFeatureIds
            .Concat(shellDescriptor.Installed.Select(shellFeature => shellFeature.Id))
            .ToHashSet();

        var alwaysEnabledIds = _alwaysEnabledFeatures.Select(shellFeature => shellFeature.Id).ToArray();

        var byDependencyOnlyFeaturesToDisable = enabledFeatures
            .Where(feature => feature.EnabledByDependencyOnly);

        var allFeaturesToDisable = featuresToDisable
            .Where(feature => !feature.EnabledByDependencyOnly && !alwaysEnabledIds.Contains(feature.Id))
            .SelectMany(feature => GetFeaturesToDisable(feature, enabledFeatureIds, force))
            // Always attempt to disable 'EnabledByDependencyOnly' features
            // to ensure we auto disable any feature that is no longer needed.
            .Union(byDependencyOnlyFeaturesToDisable)
            .Distinct()
            .Reverse()
            .ToList();

        foreach (var feature in allFeaturesToDisable)
        {
            enabledFeatureIds.Remove(feature.Id);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Disabling feature '{FeatureName}'", feature.Id);
            }

            await featureEventHandlers.InvokeAsync((handler, featureInfo) => handler.DisablingAsync(featureInfo), feature, _logger);
        }

        // The enabled 'EnabledByDependencyOnly' features were all removed above, even the ones that are still needed.
        // They have to be enabled again, but they are not missing dependencies.
        var availableFeatureIds = enabledFeatureIds
            .Concat(byDependencyOnlyFeaturesToDisable.Select(feature => feature.Id))
            .ToHashSet();

        var allFeaturesToEnable = featuresToEnable
            .Where(feature => !feature.EnabledByDependencyOnly)
            .SelectMany(feature => GetFeaturesToEnable(feature, enabledFeatureIds, availableFeatureIds, force))
            .Distinct()
            .ToList();

        foreach (var feature in allFeaturesToEnable)
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Enabling feature '{FeatureName}'", feature.Id);
            }

            await featureEventHandlers.InvokeAsync((handler, featureInfo) => handler.EnablingAsync(featureInfo), feature, _logger);
        }

        var allFeaturesToInstall = allFeaturesToEnable
            .Where(f => !installedFeatureIds.Contains(f.Id))
            .ToList();

        foreach (var feature in allFeaturesToInstall)
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Installing feature '{FeatureName}'", feature.Id);
            }

            await featureEventHandlers.InvokeAsync((handler, featureInfo) => handler.InstallingAsync(featureInfo), feature, _logger);
        }

        if (allFeaturesToEnable.Count > 0)
        {
            enabledFeatureIds.UnionWith(allFeaturesToEnable.Select(f => f.Id));
        }

        if (allFeaturesToDisable.Count > 0 || allFeaturesToEnable.Count > 0)
        {
            await _shellDescriptorManager.UpdateShellDescriptorAsync(
                shellDescriptor.SerialNumber,
                enabledFeatureIds.Select(id => new ShellFeature(id)).ToArray());

            ShellScope.AddDeferredTask(async scope =>
            {
                var featureEventHandlers = scope.ServiceProvider.GetServices<IFeatureEventHandler>();
                var logger = scope.ServiceProvider.GetRequiredService<ILogger<ShellFeaturesManager>>();

                foreach (var feature in allFeaturesToInstall)
                {
                    if (logger.IsEnabled(LogLevel.Information))
                    {
                        logger.LogInformation("Feature '{FeatureName}' was installed", feature.Id);
                    }

                    await featureEventHandlers.InvokeAsync((handler, featureInfo) => handler.InstalledAsync(featureInfo), feature, logger);
                }

                foreach (var feature in allFeaturesToEnable)
                {
                    if (logger.IsEnabled(LogLevel.Information))
                    {
                        logger.LogInformation("Feature '{FeatureName}' was enabled", feature.Id);
                    }

                    await featureEventHandlers.InvokeAsync((handler, featureInfo) => handler.EnabledAsync(featureInfo), feature, logger);
                }

                foreach (var feature in allFeaturesToDisable)
                {
                    if (logger.IsEnabled(LogLevel.Information))
                    {
                        logger.LogInformation("Feature '{FeatureName}' was disabled", feature.Id);
                    }

                    await featureEventHandlers.InvokeAsync((handler, featureInfo) => handler.DisabledAsync(featureInfo), feature, logger);
                }
            });
        }

        return (allFeaturesToDisable, allFeaturesToEnable);
    }

    /// <summary>
    /// Enables a feature.
    /// </summary>
    /// <param name="featureInfo">The info of the feature to be enabled.</param>
    /// <param name="enabledFeatureIds">The list of feature ids which are currently enabled.</param>
    /// <param name="availableFeatureIds">The list of feature ids which are not missing dependencies: the enabled ones, and the 'EnabledByDependencyOnly' ones to enable again.</param>
    /// <param name="force">Boolean parameter indicating if the missing dependencies of the feature should be enabled too. Otherwise, a feature with a missing dependency is not enabled.</param>
    /// <returns>The feature and its dependencies to enable, empty if 'force' = false and a dependency is missing.</returns>
    private List<IFeatureInfo> GetFeaturesToEnable(IFeatureInfo featureInfo, HashSet<string> enabledFeatureIds, HashSet<string> availableFeatureIds, bool force)
    {
        var featuresToEnable = _extensionManager
            .GetFeatureDependencies(featureInfo.Id)
            .Where(f => !enabledFeatureIds.Contains(f.Id))
            .ToList();

        if (!force && featuresToEnable.Any(f => f.Id != featureInfo.Id && !availableFeatureIds.Contains(f.Id)))
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(" To enable '{FeatureId}', additional features need to be enabled.", featureInfo.Id);
            }

            return [];
        }

        return featuresToEnable;
    }

    /// <summary>
    /// Disables a feature.
    /// </summary>
    /// <param name="featureInfo">The info of the feature to be disabled.</param>
    /// <param name="enabledFeatureIds">The list of feature ids which are currently enabled.</param>
    /// <param name="force">Boolean parameter indicating if the enabled dependents of the feature should be disabled too. Otherwise, a feature with an enabled dependent is not disabled.</param>
    /// <returns>The feature and its dependents to disable, empty if 'force' = false and a dependent is enabled.</returns>
    private List<IFeatureInfo> GetFeaturesToDisable(IFeatureInfo featureInfo, IEnumerable<string> enabledFeatureIds, bool force)
    {
        var featuresToDisable = _extensionManager
            .GetDependentFeatures(featureInfo.Id)
            .Where(f => enabledFeatureIds.Contains(f.Id))
            .ToList();

        if (featuresToDisable.Count > 1 && !force)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(" To disable '{FeatureId}', additional features need to be disabled.", featureInfo.Id);
            }

            return [];
        }

        return featuresToDisable;
    }
}
