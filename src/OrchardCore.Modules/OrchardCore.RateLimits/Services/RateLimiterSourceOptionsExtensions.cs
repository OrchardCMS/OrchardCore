using Microsoft.Extensions.Localization;
using OrchardCore.RateLimits.Core;

namespace OrchardCore.RateLimits.Services;

internal static class RateLimiterSourceOptionsExtensions
{
    /// <summary>
    /// Gets the display name of a limiter source in the current culture, or its technical name when it isn't described,
    /// as when it's registered in the service collection without <c>AddRateLimiterSource</c>.
    /// </summary>
    public static string GetDisplayName(this RateLimiterSourceOptions options, IStringLocalizerFactory localizerFactory, string sourceName)
    {
        return options.Sources.TryGetValue(sourceName, out var descriptor)
            ? localizerFactory.Localize(descriptor.DisplayName).Value
            : sourceName;
    }

    /// <summary>
    /// Gets the description of a limiter source in the current culture, or an empty string when it isn't described.
    /// </summary>
    public static string GetDescription(this RateLimiterSourceOptions options, IStringLocalizerFactory localizerFactory, string sourceName)
    {
        return options.Sources.TryGetValue(sourceName, out var descriptor)
            ? localizerFactory.Localize(descriptor.Description).Value
            : string.Empty;
    }
}
