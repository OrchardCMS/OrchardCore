namespace OrchardCore.Media;

/// <summary>
/// How a text editor handles the images pasted from the clipboard.
/// </summary>
public enum PasteImageMode
{
    /// <summary>
    /// The editor keeps its own behavior: the Trumbowyg editors insert the pasted images inline, as Base64 data, and the
    /// EasyMDE editors don't insert them.
    /// </summary>
    Default = 0,

    /// <summary>
    /// The pasted images are uploaded to the media library, in <see cref="PasteImageSettings.Folder"/>, and inserted
    /// from there.
    /// </summary>
    Media = 1,

    /// <summary>
    /// The pasted images are ignored.
    /// </summary>
    Disabled = 2,
}
