using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.Admin;

namespace OrchardCore.ContentTypes.ViewModels;

public class ListContentTypesViewModel
{
    public bool ShowGrouping { get; set; } = true;

    [BindNever]
    public IEnumerable<EditTypeViewModel> Types { get; set; }

    /// <summary>
    /// The data context for rendering the rows in the configured layout.
    /// </summary>
    public AdminListContext List { get; set; }
}
