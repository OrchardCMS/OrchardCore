using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace OrchardCore.Search.ViewModels;

public class SearchFormViewModel
{
    public string Terms { get; set; }

    public string Index { get; set; }

    [BindNever]
    public string Placeholder { get; set; }
}
