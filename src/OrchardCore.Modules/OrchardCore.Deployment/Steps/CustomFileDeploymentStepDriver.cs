using Microsoft.Extensions.Localization;
using OrchardCore.Deployment.Services;
using OrchardCore.Deployment.ViewModels;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Mvc.ModelBinding;

namespace OrchardCore.Deployment.Steps;

public sealed class CustomFileDeploymentStepDriver : DisplayDriver<DeploymentStep, CustomFileDeploymentStep>
{
    private readonly IStringLocalizer S;

    /// <summary>Creates the file editor with shared deployment validation.</summary>
    public CustomFileDeploymentStepDriver(IStringLocalizer<CustomFileDeploymentStepDriver> localizer) => S = localizer;

    public override Task<IDisplayResult> DisplayAsync(CustomFileDeploymentStep step, BuildDisplayContext context)
    {
        return
            CombineAsync(
                View("CustomFileDeploymentStep_Fields_Summary", step).Location(OrchardCoreConstants.DisplayType.Summary, "Content"),
                View("CustomFileDeploymentStep_Fields_Thumbnail", step).Location("Thumbnail", "Content")
            );
    }

    public override IDisplayResult Edit(CustomFileDeploymentStep step, BuildEditorContext context)
    {
        return Initialize<CustomFileDeploymentStepViewModel>("CustomFileDeploymentStep_Fields_Edit", model =>
        {
            model.FileContent = step.FileContent;
            model.FileName = step.FileName;
        }).Location(l => l.Zone("Content").Card(DeploymentLocalizationSources.File, "10"));
    }

    public override async Task<IDisplayResult> UpdateAsync(CustomFileDeploymentStep step, UpdateEditorContext context)
    {
        var candidate = new CustomFileDeploymentStep { FileName = step.FileName, FileContent = step.FileContent };
        await context.Updater.TryUpdateModelAsync(candidate, Prefix, x => x.FileName, x => x.FileContent);
        var errors = DeploymentStepValidation.Validate(candidate);
        foreach (var messages in errors.Values)
        {
            foreach (var message in messages)
            {
#pragma warning disable OCLOC104 // The messages are declared in DeploymentStepValidation.
                context.Updater.ModelState.AddModelError(Prefix, nameof(CustomFileDeploymentStepViewModel.FileName), S[message]);
#pragma warning restore OCLOC104
            }
        }
        if (errors.Count == 0)
        {
            DeploymentStepValidation.Normalize(candidate);
            step.FileName = candidate.FileName;
            step.FileContent = candidate.FileContent;
        }

        if (!string.IsNullOrWhiteSpace(step.FileName))
        {
            if (step.FileName.StartsWith('/') || Path.IsPathFullyQualified(step.FileName))
            {
                context.Updater.ModelState.AddModelError(Prefix, nameof(step.FileName), S["A virtual path is required."]);
            }
            // The specific base path here doesn't matter, we just want to see if the generated physical path would be
            // out of bounds.
            else if (PathExtensions.IsOutsideOfBasePath(Path.GetTempPath(), step.FileName))
            {
                context.Updater.ModelState.AddModelError(Prefix, nameof(step.FileName), S["Path must be relative to the base directory."]);
            }
        }

        return Edit(step, context);
    }
}
