using Microsoft.Extensions.Options;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Shapes;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Features.Models;

namespace OrchardCore.Features.Drivers;

/// <summary>
/// Builds the row of the features admin list, and the details of a feature shown beside it. Each shape of a row is
/// placed in the zone that the matching <see cref="Admin.Models.AdminListColumn"/> of <see cref="FeaturesAdminList"/>
/// renders.
/// </summary>
public sealed class FeatureEntryDisplayDriver : DisplayDriver<FeatureEntry>
{
    private readonly FeaturesOptions _options;

    public FeatureEntryDisplayDriver(IOptions<FeaturesOptions> options)
    {
        _options = options.Value;
    }

    public override IDisplayResult Display(FeatureEntry entry, BuildDisplayContext context)
    {
        if (context.DisplayType == OrchardCoreConstants.DisplayType.DetailAdmin)
        {
            return Combine(
                View("FeatureEntry_Status_DetailAdmin", entry)
                    .Location(OrchardCoreConstants.DisplayType.DetailAdmin, "Content:1"),
                View("FeatureEntry_Links_DetailAdmin", entry)
                    .Location(OrchardCoreConstants.DisplayType.DetailAdmin, "Content:5")
                    .RenderWhen(() => Task.FromResult(entry.DocumentationUrl != null)),
                View("FeatureEntry_Dependencies_DetailAdmin", entry)
                    .Location(OrchardCoreConstants.DisplayType.DetailAdmin, "Content:10"),
                View("FeatureEntry_Info_DetailAdmin", entry)
                    .Location(OrchardCoreConstants.DisplayType.DetailAdmin, "Content:15"),
                View("FeatureEntry_Videos_DetailAdmin", entry)
                    .Location(OrchardCoreConstants.DisplayType.DetailAdmin, "Content:20")
                    .RenderWhen(() => Task.FromResult(_options.ShowVideos && entry.Videos.Count > 0))
            );
        }

        if (context.DisplayType is OrchardCoreConstants.DisplayType.SummaryAdmin or OrchardCoreConstants.DisplayType.SummaryAdminGrid
            && context.Shape is Shape rowShape)
        {
            var descriptor = entry.Feature.Descriptor;

            // The search matches the id too, though only the details show it.
            rowShape.Attributes["data-filter-value"] = $"{descriptor.Name} {descriptor.Id} {descriptor.Description}";
            rowShape.Attributes["data-is-on-demand"] = descriptor.EnabledByDependencyOnly.ToString().ToLowerInvariant();
            rowShape.Attributes["data-is-always-enabled"] = entry.IsAlwaysEnabled.ToString().ToLowerInvariant();
            rowShape.Attributes["data-is-enabled"] = entry.Feature.IsEnabled.ToString().ToLowerInvariant();

            // The script follows the dependencies to show which other features a change turns on or off.
            rowShape.Attributes["data-feature-id"] = descriptor.Id;
            rowShape.Attributes["data-dependencies"] = string.Join(' ', entry.DirectDependencies.Concat(entry.IndirectDependencies).Select(dependency => dependency.Id));
        }

        return Combine(
            View("FeatureEntry_Fields_SummaryAdmin", entry)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Content:1")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Name:1"),
            View("FeatureEntry_Description_SummaryAdmin", entry)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Description:5")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Name:5"),
            View("FeatureEntry_Toggle_SummaryAdmin", entry)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Toggle:5")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Enabled:5")
        );
    }
}
