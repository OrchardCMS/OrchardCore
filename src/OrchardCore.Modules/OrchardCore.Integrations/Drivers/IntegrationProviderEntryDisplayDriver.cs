using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Shapes;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Integrations.Models;
using OrchardCore.Integrations.Services;
using OrchardCore.Integrations.ViewModels;

namespace OrchardCore.Integrations.Drivers;

/// <summary>
/// Renders the rows of the Integrations page, one per provider that has integrations.
/// </summary>
internal sealed class IntegrationProviderEntryDisplayDriver : DisplayDriver<IntegrationProviderEntry>
{
    private readonly IntegrationDefaults _defaults;

    public IntegrationProviderEntryDisplayDriver(IntegrationDefaults defaults)
    {
        _defaults = defaults;
    }

    public override async Task<IDisplayResult> DisplayAsync(IntegrationProviderEntry entry, BuildDisplayContext context)
    {
        if (context.DisplayType is OrchardCoreConstants.DisplayType.SummaryAdmin or OrchardCoreConstants.DisplayType.SummaryAdminGrid
            && context.Shape is Shape rowShape)
        {
            rowShape.Classes.Add("item");
            rowShape.Attributes["data-filter-value"] = string.Join(' ', [entry.DisplayName, .. entry.Integrations.Select(integration => integration.Name)]).ToLowerInvariant();
            rowShape.Attributes["data-provider"] = entry.ProviderName;
        }

        var defaultTypes = new List<IntegrationTypeEntry>();
        IReadOnlyList<IntegrationTypeEntry> defaultCandidateTypes = [];

        // The provider holds the default integration of a type when one of its integrations is.
        foreach (var integration in entry.Integrations)
        {
            var (types, candidateTypes) = await _defaults.GetTypesAsync(entry.Provider, integration);

            defaultTypes.AddRange(types.Where(type => !defaultTypes.Contains(type)));

            if (integration == entry.Single)
            {
                defaultCandidateTypes = candidateTypes;
            }
        }

        void Populate(IntegrationProviderEntrySummaryViewModel model)
        {
            model.Entry = entry;
            model.DefaultTypes = defaultTypes;
            model.DefaultCandidateTypes = defaultCandidateTypes;
        }

        var results = new List<IDisplayResult>
        {
            Initialize<IntegrationProviderEntrySummaryViewModel>("IntegrationProviderEntry_Fields_SummaryAdmin", Populate)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Content:1")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Name:1"),
            Initialize<IntegrationProviderEntrySummaryViewModel>("IntegrationProviderEntry_DefaultTags_SummaryAdmin", Populate)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Tags:5")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Type:5"),
            Initialize<IntegrationProviderEntrySummaryViewModel>("IntegrationProviderEntry_Status_SummaryAdmin", Populate)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Meta:5")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Status:5"),
            Initialize<IntegrationProviderEntrySummaryViewModel>("IntegrationProviderEntry_Buttons_SummaryAdmin", Populate)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Actions:5")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Actions:5"),
        };

        // A provider with several integrations is managed from their page, so its menu only adds one. The menu of a
        // single integration of the configuration only has the action making it the default.
        if (entry.Provider is not null
            && ((entry.HasInstances && entry.Provider.AllowMultipleInstances)
                || (entry.Single is not null && (!entry.Single.IsReadOnly || defaultCandidateTypes.Count > 0))))
        {
            results.Add(Initialize<IntegrationProviderEntrySummaryViewModel>("IntegrationProviderEntry_ActionsMenuItems_SummaryAdmin", Populate)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "ActionsMenu:5")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "ActionsMenu:5"));
        }

        return Combine(results);
    }
}
