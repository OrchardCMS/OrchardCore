using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.DisplayManagement;

namespace OrchardCore.Deployment.ViewModels;

/// <summary>
/// Represents the unified recipe and deployment package import page.
/// </summary>
public class ImportViewModel
{
    /// <summary>
    /// Gets or sets the selected import source. Defaults to <see cref="ImportSource.Json"/>.
    /// </summary>
    public ImportSource Source { get; set; } = ImportSource.Json;

    /// <summary>
    /// Gets or sets the recipe JSON text when <see cref="Source"/> is <see cref="ImportSource.Json"/>.
    /// </summary>
    public string Json { get; set; }

    /// <summary>
    /// Gets or sets the uploaded deployment package (.zip) or recipe file (.json) when <see cref="Source"/> is <see cref="ImportSource.File"/>.
    /// </summary>
    public IFormFile ImportedPackage { get; set; }

    /// <summary>
    /// Gets or sets the editor shape built by the display drivers of <see cref="ImportViewModel"/>.
    /// </summary>
    [BindNever]
    public IShape Editor { get; set; }
}
