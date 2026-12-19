using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.Dashboards.Models;

namespace OrchardCore.Dashboards.ViewModels;

public class DashboardPartTitleViewModel
{
    public string Title { get; set; }

    public bool ShowTitle { get; set; }

    [BindNever]
    public DashboardPart DashboardPart { get; set; }
}
