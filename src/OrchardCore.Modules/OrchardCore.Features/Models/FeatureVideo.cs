namespace OrchardCore.Features.Models;

/// <summary>
/// A video presenting a feature, shown in the details of the feature.
/// </summary>
public sealed class FeatureVideo
{
    /// <summary>
    /// The title of the video.
    /// </summary>
    public string Title { get; set; }

    /// <summary>
    /// The address of the video, opened in a new tab when it can't be played in the admin.
    /// </summary>
    public string Url { get; set; }

    /// <summary>
    /// The address the admin plays the video from, or <see langword="null"/> when it can't be played in the admin: the
    /// player of a YouTube video, in privacy-enhanced mode, or of a Vimeo video, which doesn't track the viewer, or the
    /// address of a video file.
    /// </summary>
    public string PlayerUrl { get; set; }

    /// <summary>
    /// How the admin plays the video: <see cref="FeatureVideoPlayer.Embed"/> in a frame,
    /// <see cref="FeatureVideoPlayer.File"/> with the video player of the browser, or
    /// <see cref="FeatureVideoPlayer.None"/> when it opens in a new tab.
    /// </summary>
    public FeatureVideoPlayer Player { get; set; }
}

/// <summary>
/// How the admin plays a video.
/// </summary>
public enum FeatureVideoPlayer
{
    /// <summary>
    /// The video can't be played in the admin, and opens in a new tab.
    /// </summary>
    None,

    /// <summary>
    /// The video is played in a frame showing the player of its service, such as YouTube or Vimeo.
    /// </summary>
    Embed,

    /// <summary>
    /// The video is a file, played with the video player of the browser.
    /// </summary>
    File,
}
