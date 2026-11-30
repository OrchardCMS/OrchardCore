namespace OrchardCore.Features;

/// <summary>
/// The options of the features page, bound to the <c>OrchardCore:Features</c> configuration section, or to
/// <c>OrchardCore:{TenantName}:Features</c> for a tenant.
/// </summary>
public sealed class FeaturesOptions
{
    /// <summary>
    /// Whether the details of a feature list the videos presenting it, and play them in the admin. Defaults to
    /// <see langword="true"/>.
    /// </summary>
    public bool ShowVideos { get; set; } = true;
}
