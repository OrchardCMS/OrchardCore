using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.AdminMenu.Models;
using OrchardCore.DisplayManagement;

namespace OrchardCore.AdminMenu.ViewModels;

public class AdminNodeEditViewModel
{
    public string AdminMenuId { get; set; }
    public string AdminNodeId { get; set; }
    public string AdminNodeType { get; set; }

    public int Priority { get; set; }
    public string Position { get; set; }

    public Shape Editor { get; set; }

    [BindNever]
    public AdminNode AdminNode { get; set; }
}
