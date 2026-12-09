namespace OrchardCore.Media;

/// <summary>
/// How an HTML editor handles the images pasted from the clipboard.
/// </summary>
public enum PasteImageMode
{
    /// <summary>
    /// The editor keeps its own behavior: the Trumbowyg editors insert the pasted images inline, as Base64 data.
    /// </summary>
    Default = 0,

    /// <summary>
    /// The pasted images are uploaded to the Media library, in <see cref="PasteImageSettings.Folder"/>, and inserted
    /// from there. A paste that also holds text is pasted as text only.
    /// </summary>
    Media = 1,

    /// <summary>
    /// The pasted images are ignored. A paste that also holds text is pasted as text only.
    /// </summary>
    Disabled = 2,
}
