using OrchardCore.DisplayManagement.Extensions;
using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Shell;
using OrchardCore.Features.Models;
using OrchardCore.Features.ViewModels;

namespace OrchardCore.Features.Services;

public class FeatureService
{
    private readonly IShellFeaturesManager _shellFeaturesManager;
    private readonly IExtensionManager _extensionManager;

    public FeatureService(IShellFeaturesManager shellFeaturesManager, IExtensionManager extensionManager)
    {
        _shellFeaturesManager = shellFeaturesManager;
        _extensionManager = extensionManager;
    }

    public async Task<IEnumerable<IFeatureInfo>> GetAvailableFeatures()
    {
        return (await _shellFeaturesManager.GetAvailableFeaturesAsync()).Where(feature => !feature.IsTheme());
    }

    public async Task<IFeatureInfo> GetAvailableFeature(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return null;
        }

        return (await GetAvailableFeatures()).FirstOrDefault(feature => feature.Id == id);
    }

    public async Task<IEnumerable<IFeatureInfo>> GetAvailableFeatures(string[] ids)
    {
        if (ids == null || ids.Length == 0)
        {
            return [];
        }

        return (await GetAvailableFeatures()).Where(feature => ids.Contains(feature.Id));
    }

    public async Task<IEnumerable<ModuleFeature>> GetModuleFeaturesAsync()
    {
        var enabledFeatures = await _shellFeaturesManager.GetEnabledFeaturesAsync();
        var alwaysEnabledFeatures = await _shellFeaturesManager.GetAlwaysEnabledFeaturesAsync();

        var moduleFeatures = new List<ModuleFeature>();

        foreach (var moduleFeatureInfo in await GetAvailableFeatures())
        {
            var dependentFeatures = _extensionManager.GetDependentFeatures(moduleFeatureInfo.Id);
            var featureDependencies = _extensionManager.GetFeatureDependencies(moduleFeatureInfo.Id);

            var moduleFeature = new ModuleFeature
            {
                Descriptor = moduleFeatureInfo,
                IsEnabled = enabledFeatures.Contains(moduleFeatureInfo),
                EnabledByDependencyOnly = moduleFeatureInfo.EnabledByDependencyOnly,
                IsAlwaysEnabled = alwaysEnabledFeatures.Contains(moduleFeatureInfo),
                // The features enabled with their dependencies follow them, so they don't prevent disabling a feature.
                EnabledDependentFeatures = dependentFeatures.Where(x => x.Id != moduleFeatureInfo.Id && !x.EnabledWithDependencies && enabledFeatures.Contains(x)).ToList(),
                FeatureDependencies = featureDependencies.Where(d => d.Id != moduleFeatureInfo.Id).ToList(),
            };

            moduleFeatures.Add(moduleFeature);
        }

        return moduleFeatures;
    }

    /// <summary>
    /// Disables and enables features in a single update of the tenant, with their dependents and dependencies.
    /// </summary>
    /// <param name="featuresToDisable">The features to disable, with the enabled features depending on them.</param>
    /// <param name="featuresToEnable">The features to enable, with the features they depend on.</param>
    /// <returns>The features that were disabled and the features that were enabled.</returns>
    public Task<(IEnumerable<IFeatureInfo> Disabled, IEnumerable<IFeatureInfo> Enabled)> UpdateFeaturesAsync(
        IEnumerable<IFeatureInfo> featuresToDisable,
        IEnumerable<IFeatureInfo> featuresToEnable)
    {
        return _shellFeaturesManager.UpdateFeaturesAsync(featuresToDisable, featuresToEnable, force: true);
    }

    public async Task EnableOrDisableFeaturesAsync(IEnumerable<IFeatureInfo> features, FeaturesBulkAction action, bool? force, Func<IEnumerable<IFeatureInfo>, bool, Task> notifyAsync)
    {
        switch (action)
        {
            case FeaturesBulkAction.Enable:
                await _shellFeaturesManager.EnableFeaturesAsync(features, force == true);
                await notifyAsync(features, true);
                break;
            case FeaturesBulkAction.Disable:
                await _shellFeaturesManager.DisableFeaturesAsync(features, force == true);
                await notifyAsync(features, false);
                break;
            default:
                break;
        }
    }
}
