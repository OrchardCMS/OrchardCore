namespace OrchardCore.Taxonomies.ViewModels;

/// <summary>
/// The model of the <c>TermEditorActions</c> shape, which replaces the actions of a content item in the editor of a term.
/// </summary>
public class TermEditorActionsViewModel
{
    /// <summary>
    /// The ID of the content item of the taxonomy the term belongs to.
    /// </summary>
    public string TaxonomyContentItemId { get; set; }
}
