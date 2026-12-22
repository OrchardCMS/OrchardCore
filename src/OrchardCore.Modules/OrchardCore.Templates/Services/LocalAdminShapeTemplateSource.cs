using Microsoft.AspNetCore.Http;
using OrchardCore.Admin;
using OrchardCore.DisplayManagement;

namespace OrchardCore.Templates.Services;

/// <summary>
/// Renders the shapes of the admin with the admin templates edited in the admin.
/// </summary>
public sealed class LocalAdminShapeTemplateSource : IShapeTemplateSource
{
    private readonly AdminTemplatesManager _templatesManager;
    private readonly AdminPreviewTemplatesProvider _previewTemplatesProvider;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public LocalAdminShapeTemplateSource(
        AdminTemplatesManager templatesManager,
        AdminPreviewTemplatesProvider previewTemplatesProvider,
        IHttpContextAccessor httpContextAccessor)
    {
        _templatesManager = templatesManager;
        _previewTemplatesProvider = previewTemplatesProvider;
        _httpContextAccessor = httpContextAccessor;
    }

    public async ValueTask<ShapeTemplates> GetTemplatesAsync()
    {
        if (!AdminAttribute.IsApplied(_httpContextAccessor.HttpContext))
        {
            return null;
        }

        return DocumentShapeTemplates.Get(
            await _templatesManager.GetTemplatesDocumentAsync(),
            _previewTemplatesProvider.GetTemplates(),
            "AdminTemplates");
    }
}
