using OrchardCore.ContentManagement;

namespace OrchardCore.Taxonomies.ViewModels;

/// <summary>
/// The model of the <c>TermItem</c> and <c>TermContentItem</c> shapes. The items of the shape are the sub terms.
/// </summary>
public class TermItemViewModel
{
    /// <summary>
    /// The level of the term in the taxonomy, from zero.
    /// </summary>
    public int Level { get; set; }

    /// <summary>
    /// The hierarchy the term is rendered in.
    /// </summary>
    public TermViewModel Term { get; set; }

    /// <summary>
    /// The content item of the term.
    /// </summary>
    public ContentItem TermContentItem { get; set; }

    /// <summary>
    /// The content item of the taxonomy.
    /// </summary>
    public ContentItem TaxonomyContentItem { get; set; }

    /// <summary>
    /// The sub terms.
    /// </summary>
    public ContentItem[] Terms { get; set; } = [];
}
