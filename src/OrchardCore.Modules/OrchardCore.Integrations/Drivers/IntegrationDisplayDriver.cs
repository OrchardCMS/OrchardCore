using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Shapes;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Integrations.Models;
using OrchardCore.Integrations.ViewModels;

namespace OrchardCore.Integrations.Drivers;

/// <summary>
/// Renders the rows of the Integrations page, and the editor of the name and status every integration has.
/// The settings of an integration are edited by the display drivers of its provider.
/// </summary>
internal sealed class IntegrationDisplayDriver : DisplayDriver<Integration>
{
    private readonly IIntegrationProviderManager _providerManager;
    private readonly IEnumerable<IDefaultIntegrationStore> _defaultStores;
    private readonly Dictionary<string, string> _defaultIds = new(StringComparer.OrdinalIgnoreCase);

    internal readonly IStringLocalizer S;

    public IntegrationDisplayDriver(
        IIntegrationProviderManager providerManager,
        IEnumerable<IDefaultIntegrationStore> defaultStores,
        IStringLocalizer<IntegrationDisplayDriver> stringLocalizer)
    {
        _providerManager = providerManager;
        _defaultStores = defaultStores;
        S = stringLocalizer;
    }

    public override async Task<IDisplayResult> DisplayAsync(Integration integration, BuildDisplayContext context)
    {
        if (context.DisplayType is OrchardCoreConstants.DisplayType.SummaryAdmin or OrchardCoreConstants.DisplayType.SummaryAdminGrid
            && context.Shape is Shape rowShape)
        {
            rowShape.Classes.Add("item");
            rowShape.Attributes["data-filter-value"] = integration.Name?.ToLowerInvariant() ?? string.Empty;
        }

        var provider = await _providerManager.FindByNameAsync(integration.ProviderName);
        var defaultTypes = new List<IntegrationTypeEntry>();
        var defaultCandidateTypes = new List<IntegrationTypeEntry>();

        // An integration is the default one of each of its types separately.
        if (provider is not null && provider.IsEnabled)
        {
            foreach (var type in provider.Types)
            {
                var store = _defaultStores.FirstOrDefault(store => string.Equals(store.IntegrationType, type.Name, StringComparison.OrdinalIgnoreCase));

                if (store is null)
                {
                    continue;
                }

                if (string.Equals(await GetDefaultIdAsync(store), integration.Id, StringComparison.Ordinal))
                {
                    defaultTypes.Add(type);
                }
                else if (integration.IsEnabled)
                {
                    defaultCandidateTypes.Add(type);
                }
            }
        }

        var canBeDefault = defaultCandidateTypes.Count > 0;

        void Populate(IntegrationSummaryViewModel model)
        {
            model.Integration = integration;
            model.Provider = provider;
            model.DefaultTypes = defaultTypes;
            model.DefaultCandidateTypes = defaultCandidateTypes;
        }

        var results = new List<IDisplayResult>
        {
            Initialize<IntegrationSummaryViewModel>("Integration_Checkbox_SummaryAdmin", Populate)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Checkbox:1")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Select:1"),
            Initialize<IntegrationSummaryViewModel>("Integration_Fields_SummaryAdmin", Populate)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Content:1")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Name:1"),
            Initialize<IntegrationSummaryViewModel>("Integration_DefaultTags_SummaryAdmin", Populate)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Tags:5")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Provider:5"),
            Initialize<IntegrationSummaryViewModel>("Integration_Status_SummaryAdmin", Populate)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Meta:5")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Status:5"),
            Initialize<IntegrationSummaryViewModel>("Integration_Buttons_SummaryAdmin", Populate)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Actions:5")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Actions:5"),
        };

        // The integrations of the configuration can't be changed, so their menu only has the action making them the default.
        if (!integration.IsReadOnly || canBeDefault)
        {
            results.Add(Initialize<IntegrationSummaryViewModel>("Integration_ActionsMenuItems_SummaryAdmin", Populate)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "ActionsMenu:5")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "ActionsMenu:5"));
        }

        return Combine(results);
    }

    public override async Task<IDisplayResult> EditAsync(Integration integration, BuildEditorContext context)
    {
        var provider = await _providerManager.FindByNameAsync(integration.ProviderName);

        return Initialize<IntegrationFieldsViewModel>("IntegrationFields_Edit", model =>
        {
            model.Name = integration.Name;
            model.IsEnabled = integration.IsEnabled;
            model.Provider = provider;
        }).Location(l => l.Zone("Content", "1").Card(S["General"], "1"));
    }

    public override async Task<IDisplayResult> UpdateAsync(Integration integration, UpdateEditorContext context)
    {
        var model = new IntegrationFieldsViewModel();

        await context.Updater.TryUpdateModelAsync(model, Prefix);

        integration.Name = model.Name?.Trim();
        integration.IsEnabled = model.IsEnabled;

        return await EditAsync(integration, context);
    }

    private async Task<string> GetDefaultIdAsync(IDefaultIntegrationStore store)
    {
        if (!_defaultIds.TryGetValue(store.IntegrationType, out var id))
        {
            _defaultIds[store.IntegrationType] = id = await store.GetDefaultIdAsync();
        }

        return id;
    }
}
