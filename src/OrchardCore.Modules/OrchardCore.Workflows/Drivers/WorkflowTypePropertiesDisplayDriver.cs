using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Localization;
using OrchardCore.Workflows.ViewModels;

namespace OrchardCore.Workflows.Drivers;

/// <summary>
/// Builds the editor of the properties of a workflow type, on the pages creating and cloning a workflow type and on
/// the Workflow tab of the designer, whose fields are grouped in cards by their placement.
/// </summary>
internal sealed class WorkflowTypePropertiesDisplayDriver : DisplayDriver<WorkflowTypePropertiesViewModel>
{
    public override IDisplayResult Edit(WorkflowTypePropertiesViewModel model, BuildEditorContext context)
    {
        // The clone page shows the locking settings in an Advanced tab, next to the Properties tab.
        var tabs = model.Page == WorkflowTypePropertiesPage.Clone;

        return Combine(
            View("WorkflowTypeGeneral_Edit", model)
                .Location(l => InTab(l.Zone("Content", "1"), tabs, WorkflowsLocalizationSources.Properties, "10").Card(CommonLocalizationSources.General, "10")),
            View("WorkflowTypeExecution_Edit", model)
                .Location(l => InTab(l.Zone("Content", "2"), tabs, WorkflowsLocalizationSources.Properties, "10").Card(WorkflowsLocalizationSources.Execution, "20")),
            View("WorkflowTypeHistory_Edit", model)
                .Location(l => InTab(l.Zone("Content", "3"), tabs, WorkflowsLocalizationSources.Properties, "10").Card(WorkflowsLocalizationSources.History, "30")),
            View("WorkflowTypeLocking_Edit", model)
                .Location(l => InTab(l.Zone("Content", "4"), tabs, WorkflowsLocalizationSources.Advanced, "20").Card(WorkflowsLocalizationSources.Locking, "40")));
    }

    public override async Task<IDisplayResult> UpdateAsync(WorkflowTypePropertiesViewModel model, UpdateEditorContext context)
    {
        await context.Updater.TryUpdateModelAsync(model, Prefix,
            m => m.Name,
            m => m.IsEnabled,
            m => m.InstanceLimit,
            m => m.IsActivity,
            m => m.BranchingMode,
            m => m.FaultOnScriptErrors,
            m => m.DeleteFinishedWorkflows,
            m => m.RecordActivityData,
            m => m.LockTimeout,
            m => m.LockExpiration);

        return Edit(model, context);
    }

    // The fields keep the names the pages post, which the controllers validate and the designer reads.
    protected override void BuildPrefix(WorkflowTypePropertiesViewModel model, string htmlFieldPrefix)
    {
        Prefix = htmlFieldPrefix ?? string.Empty;
    }

    private static PlacementLocationBuilder InTab(PlacementLocationBuilder location, bool tabs, LocalizationSource tab, string tabPosition)
    {
        if (!tabs)
        {
            return location;
        }

        return location.Tab(tab, tabPosition);
    }
}
