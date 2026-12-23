using OrchardCore.ContentManagement;

namespace OrchardCore.Taxonomies.ViewModels;

/// <summary>
/// The model of the <c>Term</c> shape, which renders the hierarchy of the terms of a taxonomy. The taxonomy is found
/// from its alias, or from its content item ID.
/// </summary>
public class TermViewModel
{
    /// <summary>
    /// The handle of the taxonomy, for instance <c>alias:categories</c>.
    /// </summary>
    public string Alias { get; set; }

    /// <summary>
    /// The ID of the content item of the taxonomy, when no alias is set.
    /// </summary>
    public string TaxonomyContentItemId { get; set; }

    /// <summary>
    /// The ID of a term, to only render this one and its sub terms.
    /// </summary>
    public string TermContentItemId { get; set; }

    /// <summary>
    /// The content item of the taxonomy, or <see langword="null"/> when it isn't found.
    /// </summary>
    public ContentItem TaxonomyContentItem { get; set; }

    /// <summary>
    /// The display text of the taxonomy.
    /// </summary>
    public string TaxonomyName { get; set; }
}
