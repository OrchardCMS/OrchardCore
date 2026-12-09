using Microsoft.Extensions.Localization;
using OrchardCore.Deployment;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;

namespace OrchardCore.Integrations.Deployment;

internal sealed class AllIntegrationsDeploymentStepDriver : DisplayDriver<DeploymentStep, AllIntegrationsDeploymentStep>
{
    internal readonly IStringLocalizer S;

    public AllIntegrationsDeploymentStepDriver(IStringLocalizer<AllIntegrationsDeploymentStepDriver> stringLocalizer)
    {
        S = stringLocalizer;
    }

    public override Task<IDisplayResult> DisplayAsync(AllIntegrationsDeploymentStep step, BuildDisplayContext context)
        => CombineAsync(
            View("AllIntegrationsDeploymentStep_Summary", step).Location(OrchardCoreConstants.DisplayType.Summary, "Content"),
            View("AllIntegrationsDeploymentStep_Thumbnail", step).Location("Thumbnail", "Content"));

    public override IDisplayResult Edit(AllIntegrationsDeploymentStep step, BuildEditorContext context)
        => View("AllIntegrationsDeploymentStep_Edit", step).Location(l => l.Zone("Content").Card(S["Integrations"], "10"));
}
