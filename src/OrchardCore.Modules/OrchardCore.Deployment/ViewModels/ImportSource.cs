namespace OrchardCore.Deployment.ViewModels;

/// <summary>
/// Specifies the input source used when importing a recipe or deployment package.
/// </summary>
public enum ImportSource
{
    /// <summary>
    /// Import a recipe from JSON text entered in the editor.
    /// </summary>
    Json,

    /// <summary>
    /// Import a deployment package (.zip) or recipe file (.json) uploaded from disk.
    /// </summary>
    File,
}
