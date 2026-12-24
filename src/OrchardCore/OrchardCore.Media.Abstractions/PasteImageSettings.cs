using System.Buffers;

namespace OrchardCore.Media;

/// <summary>
/// The settings of a text editor for the images pasted from the clipboard.
/// </summary>
public class PasteImageSettings
{
    /// <summary>
    /// The default Media folder of the pasted images.
    /// </summary>
    public const string DefaultFolder = "upload/pasted";

    // The same characters on every platform, unlike Path.GetInvalidFileNameChars(). The colon excludes a drive or a URI
    // scheme, e.g. "C:/folder" or "https://host".
    private static readonly SearchValues<char> s_invalidCharacters = SearchValues.Create(":*?\"<>|");

    /// <summary>
    /// Gets or sets how the pasted images are handled.
    /// </summary>
    public PasteImageMode Mode { get; set; }

    /// <summary>
    /// Gets or sets the Media folder the pasted images are uploaded to, relative to the root of the media library,
    /// when <see cref="Mode"/> is <see cref="PasteImageMode.Media"/>.
    /// </summary>
    public string Folder { get; set; } = DefaultFolder;

    /// <summary>
    /// Normalizes a Media folder: trims it, replaces backslashes by slashes and removes the leading and trailing
    /// slashes.
    /// </summary>
    /// <param name="folder">The folder to normalize.</param>
    /// <param name="normalizedFolder">The normalized folder, or <see langword="null"/> when it isn't valid.</param>
    /// <returns><see langword="true"/> when the folder isn't empty, has no <c>.</c> or <c>..</c> segment, isn't rooted
    /// and has no invalid or control character; otherwise, <see langword="false"/>.</returns>
    public static bool TryNormalizeFolder(string folder, out string normalizedFolder)
    {
        normalizedFolder = null;

        var path = folder?.Trim().Replace('\\', '/').Trim('/');

        if (string.IsNullOrEmpty(path) || path.AsSpan().ContainsAny(s_invalidCharacters) || path.Any(char.IsControl))
        {
            return false;
        }

        foreach (var segment in path.Split('/'))
        {
            if (segment is "" or "." or ".." || segment.Trim() != segment)
            {
                return false;
            }
        }

        normalizedFolder = path;

        return true;
    }
}
