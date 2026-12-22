using OrchardCore.ContentManagement;
using OrchardCore.DisplayManagement;

namespace OrchardCore.Taxonomies.ViewModels;

/// <summary>
/// The model of the pages that create and edit a term.
/// </summary>
public class TermEditViewModel
{
    public ContentItem ContentItem { get; set; }

    public Shape Editor { get; set; }

    /// <summary>
    /// The ID of the content item of the taxonomy.
    /// </summary>
    public string TaxonomyContentItemId { get; set; }

    /// <summary>
    /// The ID of the edited term, or of the parent of a created one.
    /// </summary>
    public string TaxonomyItemId { get; set; }

    public string TaxonomyDisplayText { get; set; }

    public bool IsTaxonomyDraft { get; set; }
}
