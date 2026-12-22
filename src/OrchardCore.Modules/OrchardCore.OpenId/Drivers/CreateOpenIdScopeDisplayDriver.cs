using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Localization;
using OrchardCore.OpenId.ViewModels;

namespace OrchardCore.OpenId.Drivers;

/// <summary>
/// Builds the editor of a new OpenID scope, whose fields are grouped in cards by their placement.
/// </summary>
internal sealed class CreateOpenIdScopeDisplayDriver : DisplayDriver<CreateOpenIdScopeViewModel>
{
    public override IDisplayResult Edit(CreateOpenIdScopeViewModel model, BuildEditorContext context)
    {
        return View("CreateOpenIdScopeGeneral_Edit", model)
            .Location(l => l.Zone("Content", "1").Card(CommonLocalizationSources.General, "10"));
    }

    public override async Task<IDisplayResult> UpdateAsync(CreateOpenIdScopeViewModel model, UpdateEditorContext context)
    {
        await context.Updater.TryUpdateModelAsync(model, Prefix, m => m.DisplayName, m => m.Name, m => m.Description, m => m.Resources);

        return Edit(model, context);
    }

    // The fields keep the names the page posts, which the controller validates.
    protected override void BuildPrefix(CreateOpenIdScopeViewModel model, string htmlFieldPrefix)
    {
        Prefix = htmlFieldPrefix ?? string.Empty;
    }
}
