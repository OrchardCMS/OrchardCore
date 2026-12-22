namespace OrchardCore.Seo;

/// <summary>
/// Adds groups, rules and sitemaps to the <c>robots.txt</c> file that the site generates.
/// </summary>
/// <remarks>
/// The handlers run in the order of their registration, before the obsolete <see cref="IRobotsProvider"/> services. Several
/// handlers can add rules to the same group, for instance to the <c>*</c> group with
/// <see cref="RobotsBuilder.ForAllUserAgents"/>.
/// </remarks>
public interface IRobotsHandler
{
    /// <summary>
    /// Adds groups, rules and sitemaps to the file.
    /// </summary>
    /// <param name="builder">The builder of the file.</param>
    /// <returns>A task that completes once the handler has added its rules.</returns>
    Task BuildAsync(RobotsBuilder builder);
}
