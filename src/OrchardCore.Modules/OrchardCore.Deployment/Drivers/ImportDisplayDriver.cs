using Microsoft.Extensions.Localization;
using OrchardCore.Deployment.ViewModels;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;

namespace OrchardCore.Deployment.Drivers;

/// <summary>
/// Builds the editor of the unified import page, whose fields are grouped in cards by their placement.
/// </summary>
internal sealed class ImportDisplayDriver : DisplayDriver<ImportViewModel>
{
    internal readonly IStringLocalizer S;

    public ImportDisplayDriver(IStringLocalizer<ImportDisplayDriver> stringLocalizer)
    {
        S = stringLocalizer;
    }

    public override IDisplayResult Edit(ImportViewModel model, BuildEditorContext context)
    {
        return Initialize<ImportViewModel>("ImportForm_Edit", m =>
        {
            m.Source = model.Source;
            m.Json = model.Json;
        }).Location(l => l.Zone("Content", "1").Card(S["Recipe"], "10"));
    }

    public override async Task<IDisplayResult> UpdateAsync(ImportViewModel model, UpdateEditorContext context)
    {
        await context.Updater.TryUpdateModelAsync(model, Prefix, m => m.Source, m => m.Json, m => m.ImportedPackage);

        return Edit(model, context);
    }

    // The fields keep the names the page posts, which the controller validates and the script of the page selects.
    protected override void BuildPrefix(ImportViewModel model, string htmlFieldPrefix)
    {
        Prefix = htmlFieldPrefix ?? string.Empty;
    }
}
