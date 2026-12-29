using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Extensions.Features;

namespace OrchardCore.Environment.Shell;

public interface IShellFeaturesManager
{
    Task<IEnumerable<IFeatureInfo>> GetAvailableFeaturesAsync();
    Task<IEnumerable<IFeatureInfo>> GetEnabledFeaturesAsync();
    Task<IEnumerable<IFeatureInfo>> GetAlwaysEnabledFeaturesAsync();
    Task<IEnumerable<IFeatureInfo>> GetDisabledFeaturesAsync();

    /// <summary>
    /// Disables and enables features in a single update of the shell descriptor.
    /// </summary>
    /// <param name="featuresToDisable">The features to disable.</param>
    /// <param name="featuresToEnable">The features to enable.</param>
    /// <param name="force">
    /// <see langword="true"/> to also disable the enabled dependents of the features to disable, and to also enable the
    /// missing dependencies of the features to enable. <see langword="false"/> to skip, with a warning in the log, the
    /// features that have an enabled dependent or a missing dependency.
    /// </param>
    /// <returns>The features that were disabled, and the features that were enabled.</returns>
    Task<(IEnumerable<IFeatureInfo>, IEnumerable<IFeatureInfo>)> UpdateFeaturesAsync(
        IEnumerable<IFeatureInfo> featuresToDisable, IEnumerable<IFeatureInfo> featuresToEnable, bool force);
    Task<IEnumerable<IExtensionInfo>> GetEnabledExtensionsAsync();
}
