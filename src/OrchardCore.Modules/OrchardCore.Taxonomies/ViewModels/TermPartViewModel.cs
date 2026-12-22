using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.ContentManagement;
using OrchardCore.DisplayManagement;

namespace OrchardCore.Taxonomies.ViewModels;

/// <summary>
/// The model of the <c>TermPart</c> shape, which renders the content items of a term.
/// </summary>
public class TermPartViewModel : IContent
{
    public string TermContentItemId => ContentItem.ContentItemId;
    public string TaxonomyContentItemId { get; set; }
    public IEnumerable<ContentItem> ContentItems { get; set; }
    public Shape Pager { get; set; }

    [BindNever]
    public ContentItem ContentItem { get; set; }
}
