using Microsoft.AspNetCore.Http;
using OrchardCore.Admin;
using OrchardCore.DisplayManagement;

namespace OrchardCore.Templates.Services;

/// <summary>
/// Renders the shapes of the front end with the templates edited in the admin.
/// </summary>
public sealed class LocalShapeTemplateSource : IShapeTemplateSource
{
    private readonly TemplatesManager _templatesManager;
    private readonly PreviewTemplatesProvider _previewTemplatesProvider;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public LocalShapeTemplateSource(
        TemplatesManager templatesManager,
        PreviewTemplatesProvider previewTemplatesProvider,
        IHttpContextAccessor httpContextAccessor)
    {
        _templatesManager = templatesManager;
        _previewTemplatesProvider = previewTemplatesProvider;
        _httpContextAccessor = httpContextAccessor;
    }

    public async ValueTask<ShapeTemplates> GetTemplatesAsync()
    {
        if (AdminAttribute.IsApplied(_httpContextAccessor.HttpContext))
        {
            return null;
        }

        return DocumentShapeTemplates.Get(
            await _templatesManager.GetTemplatesDocumentAsync(),
            _previewTemplatesProvider.GetTemplates(),
            "Templates");
    }
}
