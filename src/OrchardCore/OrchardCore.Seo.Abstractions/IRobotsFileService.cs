namespace OrchardCore.Seo;

/// <summary>
/// Builds the <c>robots.txt</c> file that the site serves.
/// </summary>
public interface IRobotsFileService
{
    /// <summary>
    /// Gets the <c>robots.txt</c> file that the site serves: the static <c>robots.txt</c> file of the tenant when there
    /// is one, otherwise the file built by a <see cref="RobotsBuilder"/> from every <see cref="IRobotsHandler"/>, in
    /// the order of their registration, then from the content of every obsolete <see cref="IRobotsProvider"/>, in
    /// the reverse order of their registration.
    /// </summary>
    /// <returns>The <c>robots.txt</c> file that the site serves.</returns>
    Task<RobotsFile> GetAsync();
}
