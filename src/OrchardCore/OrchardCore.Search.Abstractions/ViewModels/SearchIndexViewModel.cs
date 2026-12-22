using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.ContentManagement;
using OrchardCore.DisplayManagement;

namespace OrchardCore.Search.ViewModels;

public class SearchIndexViewModel
{
    public string Terms { get; set; }

    public string Index { get; set; }

    [BindNever]
    public string PageTitle { get; set; }

    [BindNever]
    public SearchFormViewModel SearchForm { get; set; }

    [BindNever]
    public SearchResultsViewModel SearchResults { get; set; }

    [BindNever]
    public Shape Pager { get; set; }

    [BindNever]
    public IEnumerable<ContentItem> ContentItems { get; set; }
}
