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

        // The features enabled with their dependencies can't be disabled by hand: they are disabled with one of their
        // dependencies, and they are never stored, as they are computed when the shell descriptor is loaded.
        var enabledWithDependenciesIds = _extensionManager.GetFeatures()
            .Where(feature => feature.EnabledWithDependencies)
            .Select(feature => feature.Id)
            .ToHashSet(StringComparer.Ordinal);

        var allFeaturesToDisable = featuresToDisable
            .Where(feature => !feature.EnabledByDependencyOnly
                && !alwaysEnabledIds.Contains(feature.Id)
                && !enabledWithDependenciesIds.Contains(feature.Id))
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
        }

        var allFeaturesToEnable = featuresToEnable
            .Where(feature => !feature.EnabledByDependencyOnly)
            .SelectMany(feature => GetFeaturesToEnable(feature, enabledFeatureIds, force))
            .Distinct()
            .ToList();

        enabledFeatureIds.UnionWith(allFeaturesToEnable.Select(feature => feature.Id));

        UpdateFeaturesEnabledWithDependencies(enabledFeatures, enabledFeatureIds, enabledWithDependenciesIds, allFeaturesToDisable, allFeaturesToEnable);

        foreach (var feature in allFeaturesToDisable)
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Disabling feature '{FeatureName}'", feature.Id);
            }

            await featureEventHandlers.InvokeAsync((handler, featureInfo) => handler.DisablingAsync(featureInfo), feature, _logger);
        }

        foreach (var feature in allFeaturesToEnable)
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Enabling feature '{FeatureName}'", feature.Id);
            }

            await featureEventHandlers.InvokeAsync((handler, featureInfo) => handler.EnablingAsync(featureInfo), feature, _logger);
        }

        // The features enabled with their dependencies have no stored state, so they are never installed.
        var allFeaturesToInstall = allFeaturesToEnable
            .Where(f => !installedFeatureIds.Contains(f.Id) && !enabledWithDependenciesIds.Contains(f.Id))
            .ToList();

        foreach (var feature in allFeaturesToInstall)
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Installing feature '{FeatureName}'", feature.Id);
            }

            await featureEventHandlers.InvokeAsync((handler, featureInfo) => handler.InstallingAsync(featureInfo), feature, _logger);
        }

        if (allFeaturesToDisable.Count > 0 || allFeaturesToEnable.Count > 0)
        {
            await _shellDescriptorManager.UpdateShellDescriptorAsync(
                shellDescriptor.SerialNumber,
                enabledFeatureIds
                    .Where(id => !enabledWithDependenciesIds.Contains(id))
                    .Select(id => new ShellFeature(id))
                    .ToArray());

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
    /// Updates the features enabled with their dependencies after the other features are enabled or disabled, so that
    /// the events of the features whose state changes are raised.
    /// </summary>
    private void UpdateFeaturesEnabledWithDependencies(
        IFeatureInfo[] enabledFeatures,
        HashSet<string> enabledFeatureIds,
        HashSet<string> enabledWithDependenciesIds,
        List<IFeatureInfo> allFeaturesToDisable,
        List<IFeatureInfo> allFeaturesToEnable)
    {
        if (enabledWithDependenciesIds.Count == 0)
        {
            return;
        }

        enabledFeatureIds.ExceptWith(enabledWithDependenciesIds);

        var enabledWithDependencies = _extensionManager
            .GetFeaturesEnabledWithDependencies(enabledFeatureIds)
            .ToHashSet(StringComparer.Ordinal);

        enabledFeatureIds.UnionWith(enabledWithDependencies);

        // A feature whose dependencies are no longer all enabled is disabled before them.
        var featuresToDisable = enabledFeatures
            .Where(feature => enabledWithDependenciesIds.Contains(feature.Id)
                && !enabledWithDependencies.Contains(feature.Id)
                && !allFeaturesToDisable.Contains(feature))
            .ToArray();

        allFeaturesToDisable.InsertRange(0, featuresToDisable);

        // A feature that was asked to be enabled is only enabled when its dependencies are.
        allFeaturesToEnable.RemoveAll(feature => enabledWithDependenciesIds.Contains(feature.Id) && !enabledWithDependencies.Contains(feature.Id));

        // A feature whose dependencies are now all enabled is enabled after them.
        var wasEnabled = enabledFeatures.Select(feature => feature.Id).ToHashSet(StringComparer.Ordinal);

        foreach (var feature in _extensionManager.GetFeatures())
        {
            if (enabledWithDependencies.Contains(feature.Id)
                && !wasEnabled.Contains(feature.Id)
                && !allFeaturesToEnable.Contains(feature))
            {
                allFeaturesToEnable.Add(feature);
            }
        }

        // A feature that stays enabled isn't disabled.
        allFeaturesToDisable.RemoveAll(feature => enabledWithDependencies.Contains(feature.Id));
    }

    /// <summary>
    /// Enables a feature.
    /// </summary>
    /// <param name="featureInfo">The info of the feature to be enabled.</param>
    /// <param name="enabledFeatureIds">The list of feature ids which are currently enabled.</param>
    /// <param name="force">Boolean parameter indicating if the feature should enable it's dependencies.</param>
    /// <returns>An enumeration of the features to disable, empty if 'force' = true and a dependency is disabled.</returns>
    private List<IFeatureInfo> GetFeaturesToEnable(IFeatureInfo featureInfo, IEnumerable<string> enabledFeatureIds, bool force)
    {
        var featuresToEnable = _extensionManager
            .GetFeatureDependencies(featureInfo.Id)
            .Where(f => !enabledFeatureIds.Contains(f.Id))
            .ToList();

        if (featuresToEnable.Count > 1 && !force)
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
    /// <param name="force">Boolean parameter indicating if the feature should disable it's dependents.</param>
    /// <returns>An enumeration of the features to enable, empty if 'force' = true and a dependent is enabled.</returns>
    private List<IFeatureInfo> GetFeaturesToDisable(IFeatureInfo featureInfo, IEnumerable<string> enabledFeatureIds, bool force)
    {
        var featuresToDisable = _extensionManager
            .GetDependentFeatures(featureInfo.Id)
            .Where(f => enabledFeatureIds.Contains(f.Id))
            // The features enabled with their dependencies are disabled with them, so they don't block disabling one.
            .Where(f => !f.EnabledWithDependencies || f.Id == featureInfo.Id)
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
