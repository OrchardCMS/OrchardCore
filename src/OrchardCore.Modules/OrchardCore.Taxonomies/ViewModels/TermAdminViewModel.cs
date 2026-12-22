using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display.ViewModels;
using OrchardCore.Taxonomies.Models;

namespace OrchardCore.Taxonomies.ViewModels;

/// <summary>
/// The model of the <c>Content_TermAdmin</c> shape, which renders a term in the editor of a taxonomy.
/// </summary>
public class TermAdminViewModel : ContentItemViewModel
{
    public TermAdminViewModel(ContentItem contentItem)
        : base(contentItem)
    {
    }

    /// <summary>
    /// The taxonomy being edited.
    /// </summary>
    public TaxonomyPart TaxonomyPart { get; set; }

    /// <summary>
    /// The position of the term among its siblings, prefixed with the ones of its parents, e.g. <c>0-2</c>.
    /// </summary>
    public string Index { get; set; }

    /// <summary>
    /// The number of parents of the term.
    /// </summary>
    public int Depth { get; set; }
}
