using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.DisplayManagement;

namespace OrchardCore.Secrets.ViewModels;

public class SecretMigrationViewModel
{
    public string Store { get; set; }

    [BindNever]
    public IList<string> AvailableStores { get; set; } = [];

    [BindNever]
    public Shape Editor { get; set; }

    [BindNever]
    public IList<SecretMigrationResult> Results { get; set; } = [];
}
