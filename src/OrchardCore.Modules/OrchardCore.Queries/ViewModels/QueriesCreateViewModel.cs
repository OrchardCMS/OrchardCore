using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.DisplayManagement;

namespace OrchardCore.Queries.ViewModels;

public class QueriesCreateViewModel
{
    public string SourceName { get; set; }

    [BindNever]
    public Shape Editor { get; set; }
}
