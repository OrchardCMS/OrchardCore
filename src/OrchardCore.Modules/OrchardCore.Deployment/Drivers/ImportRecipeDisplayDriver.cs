using Microsoft.Extensions.Localization;
using OrchardCore.Deployment.ViewModels;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;

namespace OrchardCore.Deployment.Drivers;

internal sealed class ImportRecipeDisplayDriver : DisplayDriver<ImportRecipeViewModel>
{
    internal readonly IStringLocalizer S;

    public ImportRecipeDisplayDriver(IStringLocalizer<ImportRecipeDisplayDriver> stringLocalizer)
    {
        S = stringLocalizer;
    }

    public override IDisplayResult Edit(ImportRecipeViewModel model, BuildEditorContext context)
    {
        return Initialize<ImportRecipeViewModel>("ImportRecipe_Edit", m =>
        {
            m.Json = model.Json;
            m.SelectedMethod = model.SelectedMethod;
        })
        .Location(l => l.Zone("Content", "1").Card(S["Recipe"], "10"));
    }

    public override async Task<IDisplayResult> UpdateAsync(ImportRecipeViewModel model, UpdateEditorContext context)
    {
        await context.Updater.TryUpdateModelAsync(
            model,
            Prefix,
            m => m.Json,
            m => m.SelectedMethod);

        return Edit(model, context);
    }

    protected override void BuildPrefix(ImportRecipeViewModel model, string htmlFieldPrefix)
    {
        Prefix = htmlFieldPrefix ?? string.Empty;
    }
}
