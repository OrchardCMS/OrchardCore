using OrchardCore.DisplayManagement;

namespace OrchardCore.AdminMenu.ViewModels;

public class AdminNodeListViewModel
{
    public Models.AdminMenu AdminMenu { get; set; }
    public IDictionary<string, Shape> Thumbnails { get; set; }
}
