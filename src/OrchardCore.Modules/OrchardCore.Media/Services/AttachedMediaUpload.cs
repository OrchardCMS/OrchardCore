namespace OrchardCore.Media.Services;

/// <summary>
/// A file uploaded through an attached media field that was attached to a content item.
/// </summary>
internal sealed class AttachedMediaUpload
{
    public AttachedMediaUpload(string uploadPath, string attachedPath)
    {
        UploadPath = uploadPath;
        AttachedPath = attachedPath;
    }

    /// <summary>
    /// The path of the uploaded file in the temporary folder of the user.
    /// </summary>
    public string UploadPath { get; }

    /// <summary>
    /// The path of the file in the folder of the content item.
    /// </summary>
    public string AttachedPath { get; }

    /// <summary>
    /// Whether the uploaded file is in the temporary folder: it wasn't moved, because another file with the same content was attached in
    /// this request, or it was restored.
    /// </summary>
    public bool IsInUploadFolder { get; set; }
}
