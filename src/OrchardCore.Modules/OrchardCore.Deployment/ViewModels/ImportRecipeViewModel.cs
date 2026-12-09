using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.DisplayManagement;

namespace OrchardCore.Deployment.ViewModels;

public enum ImportMethod
{
    Json,
    File,
}

public class ImportRecipeViewModel
{
    public ImportMethod SelectedMethod { get; set; }
    public string Json { get; set; }

    [BindNever]
    public IShape Editor { get; set; }
}
