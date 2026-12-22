using OrchardCore.Contents.ViewModels;
using OrchardCore.Deployment;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Localization;

namespace OrchardCore.Contents.Deployment;

public sealed class ContentDeploymentStepDriver : DisplayDriver<DeploymentStep, ContentDeploymentStep>
{
    public override Task<IDisplayResult> DisplayAsync(ContentDeploymentStep step, BuildDisplayContext context)
    {
        return
            CombineAsync(
                View("ContentDeploymentStep_Fields_Summary", step).Location(OrchardCoreConstants.DisplayType.Summary, "Content"),
                View("ContentDeploymentStep_Fields_Thumbnail", step).Location("Thumbnail", "Content")
            );
    }

    public override IDisplayResult Edit(ContentDeploymentStep step, BuildEditorContext context)
    {
        return Combine(
            Initialize<ContentDeploymentStepViewModel>("ContentDeploymentStep_Fields_Edit", model => PopulateViewModel(step, model))
                .Location(l => l.Zone("Content", "1").Card(CommonLocalizationSources.ContentTypes, "10")),
            Initialize<ContentDeploymentStepViewModel>("ContentDeploymentStepExport_Fields_Edit", model => PopulateViewModel(step, model))
                .Location(l => l.Zone("Content", "2").Card(ContentsLocalizationSources.Export, "20")));
    }

    public override async Task<IDisplayResult> UpdateAsync(ContentDeploymentStep step, UpdateEditorContext context)
    {
        // Initializes the value to empty otherwise the model is not updated if no type is selected.
        var model = new ContentDeploymentStepViewModel { ContentTypes = [], ExportAsSetupRecipe = step.ExportAsSetupRecipe };
        await context.Updater.TryUpdateModelAsync(model, Prefix, x => x.ContentTypes, x => x.ExportAsSetupRecipe);
        ContentDeploymentStepEditor.Apply(step, model.ContentTypes, model.ExportAsSetupRecipe);

        return Edit(step, context);
    }

    private static void PopulateViewModel(ContentDeploymentStep step, ContentDeploymentStepViewModel model)
    {
        model.ContentTypes = step.ContentTypes;
        model.ExportAsSetupRecipe = step.ExportAsSetupRecipe;
    }
}
