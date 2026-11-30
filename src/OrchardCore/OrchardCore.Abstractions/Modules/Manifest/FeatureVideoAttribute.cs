namespace OrchardCore.Modules.Manifest;

/// <summary>
/// Declares a video presenting a feature of the module. The details of the feature in the admin list the videos of the
/// feature, in the order they are declared, and play them in the admin. This attribute can be applied multiple times
/// to an assembly.
/// </summary>
/// <example>
/// <code>
/// [assembly: FeatureVideo("OrchardCore.Features", "Features: Enable and Disable What Your Site Uses", "https://www.youtube.com/watch?v=BmreMHrfixM")]
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true, Inherited = false)]
public sealed class FeatureVideoAttribute : Attribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FeatureVideoAttribute"/> class.
    /// </summary>
    /// <param name="featureId">The id of the feature the video presents.</param>
    /// <param name="title">The title of the video.</param>
    /// <param name="url">The absolute URL of the video. A YouTube video is played in the admin.</param>
    public FeatureVideoAttribute(string featureId, string title, string url)
    {
        FeatureId = featureId;
        Title = title;
        Url = url;
    }

    /// <summary>
    /// Gets the id of the feature the video presents.
    /// </summary>
    public string FeatureId { get; }

    /// <summary>
    /// Gets the title of the video.
    /// </summary>
    public string Title { get; }

    /// <summary>
    /// Gets the absolute URL of the video. A YouTube video is played in the admin.
    /// </summary>
    public string Url { get; }
}
