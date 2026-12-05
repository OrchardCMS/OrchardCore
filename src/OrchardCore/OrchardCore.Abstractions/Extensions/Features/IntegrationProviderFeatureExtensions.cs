using OrchardCore.Modules.Manifest;

namespace OrchardCore.Environment.Extensions.Features;

/// <summary>
/// Provides extension methods to find out whether a feature is an integration provider.
/// </summary>
public static class IntegrationProviderFeatureExtensions
{
    /// <summary>
    /// Gets the <see cref="IntegrationProviderAttribute"/> that declares the feature, or <see langword="null"/>
    /// when the feature is not an integration provider.
    /// </summary>
    /// <param name="feature">The feature.</param>
    public static IntegrationProviderAttribute GetIntegrationProvider(this IFeatureInfo feature)
    {
        ArgumentNullException.ThrowIfNull(feature);

        var features = feature.Extension?.Manifest?.ModuleInfo?.Features;

        if (features is null)
        {
            return null;
        }

        foreach (var declaration in features)
        {
            if (declaration is IntegrationProviderAttribute provider && provider.Id == feature.Id)
            {
                return provider;
            }
        }

        return null;
    }

    /// <summary>
    /// Whether the feature is declared with an <see cref="IntegrationProviderAttribute"/>.
    /// </summary>
    /// <param name="feature">The feature.</param>
    public static bool IsIntegrationProvider(this IFeatureInfo feature)
        => feature.GetIntegrationProvider() is not null;
}
