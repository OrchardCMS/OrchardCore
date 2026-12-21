using OrchardCore.Deployment.ViewModels;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;

namespace OrchardCore.Deployment.Drivers;

/// <summary>
/// Builds the editor of the page importing a deployment package, whose fields are grouped in cards by their placement.
/// </summary>
internal sealed class ImportPackageDisplayDriver : DisplayDriver<ImportPackageViewModel>
{
    public override IDisplayResult Edit(ImportPackageViewModel model, BuildEditorContext context)
    {
        return Initialize<ImportPackageViewModel>("ImportPackageFile_Edit", m => { })
            .Location(l => l.Zone("Content", "1").Card(DeploymentLocalizationSources.Package, "10"));
    }

    public override async Task<IDisplayResult> UpdateAsync(ImportPackageViewModel model, UpdateEditorContext context)
    {
        await context.Updater.TryUpdateModelAsync(model, Prefix, m => m.ImportedPackage);

        return Edit(model, context);
    }

    // The field keeps the name the page posts, which the controller validates.
    protected override void BuildPrefix(ImportPackageViewModel model, string htmlFieldPrefix)
    {
        Prefix = htmlFieldPrefix ?? string.Empty;
    }
}
