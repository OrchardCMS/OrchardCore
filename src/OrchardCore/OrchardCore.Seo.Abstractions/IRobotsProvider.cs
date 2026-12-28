namespace OrchardCore.Seo;

/// <summary>
/// Adds text written in the <c>robots.txt</c> format to the file that the site generates.
/// </summary>
/// <remarks>
/// The text is read with <see cref="RobotsBuilder.Parse"/>, so its rules are merged into the groups of their user
/// agents, and its rules written before any <c>User-agent</c> line are added to the <c>*</c> group. Implement
/// <see cref="IRobotsHandler"/> instead to add groups, rules and sitemaps without writing text.
/// </remarks>
[Obsolete("Implement IRobotsHandler instead, which adds rules to the groups of a RobotsBuilder. This interface will be removed in a future version.")]
public interface IRobotsProvider
{
    /// <summary>
    /// Provides a way to contribute to the content of the robots.txt file.
    /// </summary>
    /// <returns>Content to add to the robots.txt file.</returns>
    Task<string> GetContentAsync();
}
