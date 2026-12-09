namespace OrchardCore.Environment.Extensions.Features;

/// <summary>
/// Computes the features declared with <see cref="Modules.Manifest.FeatureAttribute.EnabledWithDependencies"/>,
/// which are enabled whenever all their dependencies are.
/// </summary>
public static class EnabledWithDependenciesFeatureExtensions
{
    /// <summary>
    /// Gets the identifiers of the features that are enabled with their dependencies, and whose dependencies are all
    /// in the given features or in the features this method adds, which are not in the given features.
    /// </summary>
    /// <param name="extensionManager">The extension manager listing the features of the application.</param>
    /// <param name="enabledFeatureIds">The identifiers of the enabled features, their dependencies included.</param>
    /// <returns>
    /// The identifiers of the features to enable in addition, in the order they become enabled. A feature that
    /// depends on another such feature is added once the other one is, so chains of them are resolved.
    /// </returns>
    public static IReadOnlyList<string> GetFeaturesEnabledWithDependencies(this IExtensionManager extensionManager, IEnumerable<string> enabledFeatureIds)
    {
        ArgumentNullException.ThrowIfNull(extensionManager);
        ArgumentNullException.ThrowIfNull(enabledFeatureIds);

        var candidates = extensionManager.GetFeatures()
            .Where(feature => feature.EnabledWithDependencies)
            .ToList();

        if (candidates.Count == 0)
        {
            return [];
        }

        var enabled = new HashSet<string>(enabledFeatureIds, StringComparer.Ordinal);
        var added = new List<string>();

        // Iterates to a fixed point, as a feature can depend on another one that is enabled with its dependencies.
        bool changed;

        do
        {
            changed = false;

            for (var i = candidates.Count - 1; i >= 0; i--)
            {
                var feature = candidates[i];

                if (enabled.Contains(feature.Id))
                {
                    candidates.RemoveAt(i);

                    continue;
                }

                if ((feature.Dependencies ?? []).All(enabled.Contains))
                {
                    enabled.Add(feature.Id);
                    added.Add(feature.Id);
                    candidates.RemoveAt(i);
                    changed = true;
                }
            }
        }
        while (changed && candidates.Count > 0);

        return added;
    }
}
