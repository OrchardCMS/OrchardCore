using System.ComponentModel.DataAnnotations;

namespace OrchardCore.Microsoft.Authentication.ViewModels;

public class AzureADSettingsViewModel
{
    [Required]
    public string DisplayName { get; set; }

    [Required(AllowEmptyStrings = false, ErrorMessage = "Application ID is required.")]
    public string AppId { get; set; }

    [Required(AllowEmptyStrings = false, ErrorMessage = "Tenant ID is required.")]
    public string TenantId { get; set; }

    [RegularExpression(@"\/[-A-Za-z0-9+&@#\/%?=~_|!:,.;]+[-A-Za-z0-9+&@#\/%=~_|]", ErrorMessage = "Invalid path")]
    public string CallbackPath { get; set; }

    public bool SaveTokens { get; set; }
}
