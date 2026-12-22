using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Localization;
using OrchardCore.Tenants.ViewModels;

namespace OrchardCore.Tenants.Drivers;

/// <summary>
/// Builds the editor of a tenant, used to create and to edit it, whose fields are grouped in cards by their placement.
/// </summary>
internal sealed class EditTenantDisplayDriver : DisplayDriver<EditTenantViewModel>
{
    public override IDisplayResult Edit(EditTenantViewModel model, BuildEditorContext context)
    {
        model.IsNewTenant = context.IsNew;

        var results = new List<IDisplayResult>
        {
            View("TenantGeneral_Edit", model)
                .Location(l => l.Zone("Content", "1").Card(CommonLocalizationSources.General, "10")),
            View("TenantUrl_Edit", model)
                .Location(l => l.Zone("Content", "2").Card(TenantsLocalizationSources.Url, "20")),
        };

        // The setup presets of an existing tenant can only be changed until it is set up.
        if (context.IsNew || model.Recipes is not null)
        {
            results.Add(View("TenantSetup_Edit", model)
                .Location(l => l.Zone("Content", "3").Card(TenantsLocalizationSources.SetupPresets, "30")));
        }

        if (model.FeatureProfilesItems?.Count > 0)
        {
            results.Add(View("TenantFeatures_Edit", model)
                .Location(l => l.Zone("Content", "4").Card(TenantsLocalizationSources.Features, "40")));
        }

        return Combine(results);
    }

    public override async Task<IDisplayResult> UpdateAsync(EditTenantViewModel model, UpdateEditorContext context)
    {
        await context.Updater.TryUpdateModelAsync(model, Prefix,
            m => m.Name,
            m => m.Description,
            m => m.Category,
            m => m.RequestUrlPrefix,
            m => m.RequestUrlHost,
            m => m.RecipeName,
            m => m.DatabaseProvider,
            m => m.TablePrefix,
            m => m.ConnectionString,
            m => m.Schema,
            m => m.FeatureProfiles);

        return Edit(model, context);
    }

    // The fields keep the names the page posts, which the controller validates and the scripts of the page select.
    protected override void BuildPrefix(EditTenantViewModel model, string htmlFieldPrefix)
    {
        Prefix = htmlFieldPrefix ?? string.Empty;
    }
}
