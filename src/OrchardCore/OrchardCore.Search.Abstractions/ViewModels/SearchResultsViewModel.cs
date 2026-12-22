using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.ContentManagement;

namespace OrchardCore.Search.ViewModels;

public class SearchResultsViewModel
{
    public string Index { get; set; }

    [BindNever]
    public IEnumerable<ContentItem> ContentItems { get; set; }

    [BindNever]
    public Dictionary<string, IReadOnlyDictionary<string, IReadOnlyCollection<string>>> Highlights { get; set; }
}
