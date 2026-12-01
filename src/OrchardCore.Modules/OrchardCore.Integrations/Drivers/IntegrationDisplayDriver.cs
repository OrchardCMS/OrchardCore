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
        var isAvailable = provider is not null && provider.IsEnabled;
        var hasDefault = isAvailable && _defaultStores.Any(store => IsStoreOf(store, provider));
        var isDefault = hasDefault && string.Equals(await GetDefaultIdAsync(provider), integration.Id, StringComparison.Ordinal);
        var canBeDefault = hasDefault && !isDefault && integration.IsEnabled;

        void Populate(IntegrationSummaryViewModel model)
        {
            model.Integration = integration;
            model.Provider = provider;
            model.IsDefault = isDefault;
            model.CanBeDefault = canBeDefault;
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

    private async Task<string> GetDefaultIdAsync(IntegrationProvider provider)
    {
        if (!_defaultIds.TryGetValue(provider.Type.Name, out var id))
        {
            var store = _defaultStores.First(store => IsStoreOf(store, provider));

            _defaultIds[provider.Type.Name] = id = await store.GetDefaultIdAsync();
        }

        return id;
    }

    private static bool IsStoreOf(IDefaultIntegrationStore store, IntegrationProvider provider)
        => string.Equals(store.IntegrationType, provider.Type.Name, StringComparison.OrdinalIgnoreCase);
}
