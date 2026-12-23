using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.DisplayManagement;

namespace OrchardCore.Queries.ViewModels;

public class QueriesEditViewModel
{
    public string QueryId { get; set; }

    [BindNever]
    public string Name { get; set; }

    [BindNever]
    public Shape Editor { get; set; }
}
