using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Json;
using OrchardCore.Recipes.Models;
using OrchardCore.Recipes.Services;
using OrchardCore.Sitemaps.Models;
using OrchardCore.Sitemaps.Services;

namespace OrchardCore.Sitemaps.Recipes;

/// <summary>
/// This recipe step creates a set of sitemaps.
/// </summary>
public sealed class SitemapsStep : NamedRecipeStepHandler
{
    private readonly ISitemapManager _sitemapManager;
    private readonly DocumentJsonSerializerOptions _documentJsonSerializerOptions;

    internal readonly IStringLocalizer S;

    /// <summary>
    /// Initializes a new instance of the <see cref="SitemapsStep"/> class.
    /// </summary>
    /// <remarks>
    /// Kept for compatibility with 3.0.1. The missing services are resolved from the current shell scope.
    /// </remarks>
    public SitemapsStep(
        ISitemapManager sitemapManager,
        IOptions<DocumentJsonSerializerOptions> documentJsonSerializerOptions)
        : this(
            sitemapManager,
            documentJsonSerializerOptions,
            ShellScope.Services?.GetRequiredService<IStringLocalizer<SitemapsStep>>())
    {
    }

    [ActivatorUtilitiesConstructor]
    public SitemapsStep(
        ISitemapManager sitemapManager,
        IOptions<DocumentJsonSerializerOptions> documentJsonSerializerOptions,
        IStringLocalizer<SitemapsStep> stringLocalizer)
        : base("Sitemaps")
    {
        _sitemapManager = sitemapManager;
        _documentJsonSerializerOptions = documentJsonSerializerOptions.Value;
        S = stringLocalizer;
    }

    protected override async Task HandleAsync(RecipeExecutionContext context)
    {
        var model = context.Step.ToObject<SitemapStepModel>();

        foreach (var token in model.Data.Cast<JsonObject>())
        {
            var sitemap = token.ToObject<SitemapType>(_documentJsonSerializerOptions.SerializerOptions);

            if (!SitemapHelperService.IsImportableName(sitemap.Name))
            {
                context.Errors.Add(S["The sitemap '{0}' can't be imported, as its name can't contain '..' or any of the following characters: {1}.", sitemap.Name, "/ \\"]);

                continue;
            }

            await _sitemapManager.UpdateSitemapAsync(sitemap);
        }
    }

    public sealed class SitemapStepModel
    {
        public JsonArray Data { get; set; }
    }
}
