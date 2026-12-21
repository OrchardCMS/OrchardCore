using Microsoft.Extensions.Options;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Handlers;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.Dashboards.Models;

namespace OrchardCore.Dashboards.Handlers;

/// <summary>
/// Assigns the <see cref="DashboardOptions.DefaultType"/> to the widgets saved without a dashboard type, for example by a recipe,
/// and keeps the title of the widget and the display text of its content item in sync.
/// </summary>
internal sealed class DashboardPartHandler : ContentPartHandler<DashboardPart>
{
    private const string TitlePartName = "TitlePart";

    private readonly IContentDefinitionManager _contentDefinitionManager;
    private readonly DashboardOptions _options;

    public DashboardPartHandler(
        IContentDefinitionManager contentDefinitionManager,
        IOptions<DashboardOptions> options)
    {
        _contentDefinitionManager = contentDefinitionManager;
        _options = options.Value;
    }

    public override Task CreatingAsync(CreateContentContext context, DashboardPart part)
        => ApplyDefaultsAsync(part);

    public override Task ImportingAsync(ImportContentContext context, DashboardPart part)
        => ApplyDefaultsAsync(part);

    public override Task UpdatingAsync(UpdateContentContext context, DashboardPart part)
        => ApplyDefaultsAsync(part);

    private async Task ApplyDefaultsAsync(DashboardPart part)
    {
        if (string.IsNullOrEmpty(part.DashboardType) && !string.IsNullOrEmpty(_options.DefaultType))
        {
            part.DashboardType = _options.DefaultType;
        }

        // The widgets are queried by the exact name of their type, which a recipe can write in another casing.
        if (!string.IsNullOrEmpty(part.DashboardType) && _options.Types.TryGetValue(part.DashboardType, out var type))
        {
            part.DashboardType = type.Name;
        }

        // A widget saved without a title, for example by a recipe written before widgets had one, takes its display text.
        if (string.IsNullOrWhiteSpace(part.Title) && !string.IsNullOrWhiteSpace(part.ContentItem.DisplayText))
        {
            part.Title = part.ContentItem.DisplayText;
        }

        part.Apply();

        // The title names the widget in the admin when its type doesn't have a title part.
        if (!string.IsNullOrWhiteSpace(part.Title) && !await HasTitlePartAsync(part.ContentItem.ContentType))
        {
            part.ContentItem.DisplayText = part.Title;
        }
    }

    private async Task<bool> HasTitlePartAsync(string contentType)
    {
        var definition = await _contentDefinitionManager.GetTypeDefinitionAsync(contentType);

        return definition?.Parts.Any(p => p.PartDefinition.Name == TitlePartName) == true;
    }
}
