using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Layers.ViewModels;
using OrchardCore.Localization;

namespace OrchardCore.Layers.Drivers;

/// <summary>
/// Builds the editor of a layer, on the pages creating and editing a layer, whose fields and rules are grouped in
/// cards by their placement.
/// </summary>
internal sealed class LayerEditDisplayDriver : DisplayDriver<LayerEditViewModel>
{
    public override IDisplayResult Edit(LayerEditViewModel model, BuildEditorContext context)
    {
        model.IsNew = context.IsNew;

        var results = new List<IDisplayResult>
        {
            View("LayerGeneral_Edit", model)
                .Location(l => l.Zone("Content", "1").Card(CommonLocalizationSources.General, "10")),
        };

        // The rules of an existing layer, with the button adding one: the shape of its rule, built by the controller.
        if (model.LayerRule is not null)
        {
            results.Add(View("LayerRules_Edit", model)
                .Location(l => l.Zone("Content", "2").Card(LayersLocalizationSources.Rules, "20")));
        }

        return Combine(results);
    }

    public override async Task<IDisplayResult> UpdateAsync(LayerEditViewModel model, UpdateEditorContext context)
    {
        await context.Updater.TryUpdateModelAsync(model, Prefix, m => m.Name, m => m.Description);

        return Edit(model, context);
    }

    // The fields keep the names the pages post, which the controller validates.
    protected override void BuildPrefix(LayerEditViewModel model, string htmlFieldPrefix)
    {
        Prefix = htmlFieldPrefix ?? string.Empty;
    }
}
