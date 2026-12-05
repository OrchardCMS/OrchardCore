using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.Integrations.Models;

namespace OrchardCore.Integrations.ViewModels;

/// <summary>
/// The editor of the properties every integration has.
/// </summary>
public class IntegrationFieldsViewModel
{
    [Required]
    public string Name { get; set; }

    public bool IsEnabled { get; set; }

    [BindNever]
    public IntegrationProvider Provider { get; set; }
}
