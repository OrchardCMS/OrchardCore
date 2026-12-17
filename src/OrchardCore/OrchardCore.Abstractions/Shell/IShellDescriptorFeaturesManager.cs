using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Shell.Descriptor.Models;

namespace OrchardCore.Environment.Shell;

public delegate void FeatureDependencyNotificationHandler(string messageFormat, IFeatureInfo feature, IEnumerable<IFeatureInfo> features);

public interface IShellDescriptorFeaturesManager
{
    Task<(IEnumerable<IFeatureInfo> disabled, IEnumerable<IFeatureInfo> enabled)> UpdateFeaturesAsync(ShellDescriptor shellDescriptor,
        IEnumerable<IFeatureInfo> featuresToDisable, IEnumerable<IFeatureInfo> featuresToEnable, bool force);
}
