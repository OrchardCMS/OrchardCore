using System.Text.Json.Serialization;
using OrchardCore.Media.ViewModels;

namespace OrchardCore.Media.Realtime;

/// <summary>
/// The payload broadcast to the viewers of a folder when its content changes.
/// </summary>
public sealed class MediaChangedEvent
{
    /// <summary>
    /// Gets or sets what happened: <c>fileUploaded</c>, <c>fileDeleted</c>, <c>fileMoved</c>, <c>fileCopied</c>,
    /// <c>directoryCreated</c> or <c>directoryDeleted</c>.
    /// </summary>
    /// <remarks>
    /// <c>fileMoved</c> is a file renamed in its folder. A file moved to another folder is <c>fileDeleted</c> for the viewers of
    /// its former folder, and <c>fileUploaded</c> for the viewers of the other one.
    /// </remarks>
    [JsonPropertyName("action")]
    public string Action { get; set; }

    /// <summary>
    /// Gets or sets the affected path. For a renamed file this is its former path.
    /// </summary>
    [JsonPropertyName("path")]
    public string Path { get; set; }

    /// <summary>
    /// Gets or sets the new path of a renamed file.
    /// </summary>
    [JsonPropertyName("newPath")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string NewPath { get; set; }

    /// <summary>
    /// Gets or sets the added file, as the <c>GetDirectoryContent</c> endpoint returns it, or <see langword="null"/> when there
    /// is none or it couldn't be resolved. Clients then load the folder again.
    /// </summary>
    [JsonPropertyName("item")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public FileStoreEntryDto Item { get; set; }
}
