namespace OrchardCore.Seo.ViewModels;

/// <summary>
/// The preview of the <c>robots.txt</c> file that the site serves, shown on the robots settings.
/// </summary>
public class RobotsFilePreviewViewModel
{
    /// <summary>
    /// Gets or sets whether the static <c>robots.txt</c> file of the tenant is served instead of the generated content.
    /// </summary>
    public bool IsStaticFile { get; set; }

    /// <summary>
    /// Gets or sets the text of the file, as <c>/robots.txt</c> serves it.
    /// </summary>
    public string Content { get; set; }
}
