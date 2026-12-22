using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.Admin;
using OrchardCore.DisplayManagement;

namespace OrchardCore.ContentTypes.ViewModels;

public class ListContentTypesViewModel
{
    [BindNever]
    public IEnumerable<EditTypeViewModel> Types { get; set; }

    /// <summary>
    /// The data context for rendering the rows in the configured layout, or <see langword="null"/> when the user
    /// groups the content types by category.
    /// </summary>
    public AdminListContext List { get; set; }

    /// <summary>
    /// The data context of the list of each category, when the user groups the content types by category.
    /// </summary>
    public IList<AdminListContext> Groups { get; } = [];

    /// <summary>
    /// The toolbar rendered once above the <see cref="Groups"/>.
    /// </summary>
    public IShape Toolbar { get; set; }

    /// <summary>
    /// The layout selector rendered once above the <see cref="Groups"/>, which share one layout.
    /// </summary>
    public IShape LayoutSelector { get; set; }
}
