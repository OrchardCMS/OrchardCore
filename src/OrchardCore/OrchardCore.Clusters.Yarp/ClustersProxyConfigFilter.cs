using Microsoft.Extensions.Configuration;
using Yarp.ReverseProxy.Configuration;
using Yarp.ReverseProxy.Transforms;

namespace OrchardCore.Clusters;

/// <summary>
/// Proxy config filter that customizes the tenant clusters 'RouteTemplate', and rejects an invalid tenant clusters configuration.
/// </summary>
public sealed class ClustersProxyConfigFilter : IProxyConfigFilter
{
    private readonly IConfigurationSection _configurationSection;

    public ClustersProxyConfigFilter(IConfiguration configuration) =>
        _configurationSection = configuration.GetSection(ClustersOptions.ConfigurationSection);

    /// <summary>
    /// Keeps the cluster as it is, once the tenant clusters configuration is validated.
    /// </summary>
    public ValueTask<ClusterConfig> ConfigureClusterAsync(ClusterConfig origCluster, CancellationToken cancel)
    {
        ThrowIfInvalidConfiguration();

        return new ValueTask<ClusterConfig>(origCluster);
    }

    /// <summary>
    /// Customizes the tenant clusters 'RouteTemplate'.
    /// </summary>
    public ValueTask<RouteConfig> ConfigureRouteAsync(RouteConfig route, ClusterConfig cluster, CancellationToken cancel)
    {
        if (route.RouteId != ClustersOptions.RouteTemplate)
        {
            return new ValueTask<RouteConfig>(route);
        }

        ThrowIfInvalidConfiguration();

        // A tenant decides its own request size limits, as for any action allowing larger uploads.
        var configuredRoute = route with { MaxRequestBodySize = route.MaxRequestBodySize ?? -1 };

        // Backends resolve the tenant from the request, so they need the host requested by the client.
        return new ValueTask<RouteConfig>(configuredRoute.WithTransformUseOriginalHostHeader());
    }

    // YARP then keeps its last valid configuration, so that its clusters still match the last valid 'ClustersOptions'.
    private void ThrowIfInvalidConfiguration() => ClustersOptionsSetup.GetValidOptions(_configurationSection);
}
