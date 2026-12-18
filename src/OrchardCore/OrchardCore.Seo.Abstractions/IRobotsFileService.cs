namespace OrchardCore.Seo;

/// <summary>
/// Builds the <c>robots.txt</c> file that the site serves.
/// </summary>
public interface IRobotsFileService
{
    /// <summary>
    /// Gets the <c>robots.txt</c> file that the site serves: the static <c>robots.txt</c> file of the tenant when there
    /// is one, otherwise the content of every <see cref="IRobotsProvider"/>, trimmed, without the empty ones, in the
    /// reverse order of their registration.
    /// </summary>
    /// <returns>The <c>robots.txt</c> file that the site serves.</returns>
    Task<RobotsFile> GetAsync();
}
