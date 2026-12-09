namespace OrchardCore.Media;

/// <summary>
/// The settings of an HTML editor for the images pasted from the clipboard.
/// </summary>
public class PasteImageSettings
{
    /// <summary>
    /// The default Media folder of the pasted images.
    /// </summary>
    public const string DefaultFolder = "upload/pasted";

    /// <summary>
    /// Gets or sets how the pasted images are handled.
    /// </summary>
    public PasteImageMode Mode { get; set; }

    /// <summary>
    /// Gets or sets the Media folder the pasted images are uploaded to, relative to the root of the Media library,
    /// when <see cref="Mode"/> is <see cref="PasteImageMode.Media"/>.
    /// </summary>
    public string Folder { get; set; } = DefaultFolder;

    /// <summary>
    /// Builds the settings to save from the values posted by the settings editor.
    /// </summary>
    /// <param name="posted">The values posted by the settings editor.</param>
    /// <param name="saved">The settings saved before, whose folder is kept when the mode isn't
    /// <see cref="PasteImageMode.Media"/>, or <see langword="null"/> when no settings were saved.</param>
    /// <param name="settings">The settings to save, or <see langword="null"/> when the folder isn't valid, or when there
    /// is nothing to save: the mode is <see cref="PasteImageMode.Default"/> and no settings were saved, so that saving a
    /// definition doesn't add the default settings to it.</param>
    /// <returns><see langword="false"/> when the mode is <see cref="PasteImageMode.Media"/> and the folder isn't valid;
    /// otherwise, <see langword="true"/>.</returns>
    public static bool TryUpdate(PasteImageSettings posted, PasteImageSettings saved, out PasteImageSettings settings)
        => TryUpdate(posted, saved, validateFolder: true, out settings);

    /// <summary>
    /// Builds the settings to save from the values posted by the settings editor.
    /// </summary>
    /// <param name="posted">The values posted by the settings editor.</param>
    /// <param name="saved">The settings saved before, whose folder is kept when the mode isn't
    /// <see cref="PasteImageMode.Media"/>, or <see langword="null"/> when no settings were saved.</param>
    /// <param name="validateFolder">Whether the folder is validated: <see langword="false"/> when the selected editor
    /// doesn't show the setting, so that a folder the user can't see never blocks the save. An invalid folder is then
    /// replaced by the saved one.</param>
    /// <param name="settings">The settings to save, or <see langword="null"/> when the folder isn't valid, or when there
    /// is nothing to save: the mode is <see cref="PasteImageMode.Default"/> and no settings were saved.</param>
    /// <returns><see langword="false"/> when the folder is validated, the mode is <see cref="PasteImageMode.Media"/> and
    /// the folder isn't valid; otherwise, <see langword="true"/>.</returns>
    public static bool TryUpdate(PasteImageSettings posted, PasteImageSettings saved, bool validateFolder, out PasteImageSettings settings)
    {
        ArgumentNullException.ThrowIfNull(posted);

        var mode = Enum.IsDefined(posted.Mode) ? posted.Mode : PasteImageMode.Default;

        if (mode != PasteImageMode.Media)
        {
            settings = mode == PasteImageMode.Default && saved is null ? null : new PasteImageSettings
            {
                Mode = mode,
                Folder = saved?.Folder ?? DefaultFolder,
            };

            return true;
        }

        if (!TryNormalizeFolder(posted.Folder, out var folder))
        {
            if (!validateFolder)
            {
                settings = new PasteImageSettings
                {
                    Mode = mode,
                    Folder = saved?.Folder ?? DefaultFolder,
                };

                return true;
            }

            settings = null;

            return false;
        }

        settings = new PasteImageSettings
        {
            Mode = mode,
            Folder = folder,
        };

        return true;
    }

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

        if (string.IsNullOrWhiteSpace(folder))
        {
            return false;
        }

        var path = folder.Trim().Replace('\\', '/');

        // A drive or a URI scheme, e.g. "C:/folder" or "https://host".
        if (path.Contains(':'))
        {
            return false;
        }

        path = path.Trim('/');

        if (path.Length == 0)
        {
            return false;
        }

        var invalidCharacters = Path.GetInvalidFileNameChars();

        foreach (var segment in path.Split('/'))
        {
            if (segment.Length == 0 ||
                segment == "." ||
                segment == ".." ||
                segment.Trim() != segment ||
                segment.IndexOfAny(invalidCharacters) >= 0 ||
                segment.Any(char.IsControl) ||
                segment.IndexOfAny(['*', '?', '"', '<', '>', '|']) >= 0)
            {
                return false;
            }
        }

        normalizedFolder = path;

        return true;
    }
}
