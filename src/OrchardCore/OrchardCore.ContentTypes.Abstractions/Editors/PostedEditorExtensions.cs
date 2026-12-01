using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.DisplayManagement.Handlers;

namespace OrchardCore.ContentTypes.Editors;

/// <summary>
/// Reads the editor selected on the settings page of a content type part or a content part field.
/// </summary>
/// <remarks>
/// The definition passed to the settings drivers is the one saved before the post, so its editor is the previous one
/// when the user selects another editor and saves the settings at the same time. The settings of an editor can use the
/// posted editor instead, e.g. to validate a value only when the selected editor shows it.
/// </remarks>
public static class PostedEditorExtensions
{
    /// <summary>
    /// Returns the editor selected on the page, or the saved one when the page doesn't post it.
    /// </summary>
    /// <param name="context">The context of the update of the content type part settings.</param>
    /// <param name="definition">The content type part definition, as saved before the post.</param>
    /// <returns>The name of the editor, empty for the standard editor.</returns>
    public static Task<string> GetPostedEditorAsync(this UpdateTypePartEditorContext context, ContentTypePartDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        return GetPostedEditorAsync(context, definition.Editor());
    }

    /// <summary>
    /// Returns the editor selected on the page, or the saved one when the page doesn't post it.
    /// </summary>
    /// <param name="context">The context of the update of the content part field settings.</param>
    /// <param name="definition">The content part field definition, as saved before the post.</param>
    /// <returns>The name of the editor, empty for the standard editor.</returns>
    public static Task<string> GetPostedEditorAsync(this UpdatePartFieldEditorContext context, ContentPartFieldDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        return GetPostedEditorAsync(context, definition.Editor());
    }

    private static async Task<string> GetPostedEditorAsync(BuildEditorContext context, string savedEditor)
    {
        ArgumentNullException.ThrowIfNull(context);

        // The editor is posted at the prefix of the page. The standard editor posts an empty value, which binds to null:
        // whether it was posted is told by the model state.
        var prefix = context.HtmlFieldPrefix ?? string.Empty;
        var posted = new PostedEditor();

        await context.Updater.TryUpdateModelAsync(posted, prefix, m => m.Editor);

        var key = string.IsNullOrEmpty(prefix) ? nameof(PostedEditor.Editor) : $"{prefix}.{nameof(PostedEditor.Editor)}";

        return context.Updater.ModelState.ContainsKey(key) ? posted.Editor ?? string.Empty : savedEditor;
    }

    private sealed class PostedEditor
    {
        public string Editor { get; set; }
    }
}
