namespace OrchardCore.Workflows.ViewModels;

/// <summary>
/// The model of the <c>WorkflowInstancesFilters</c> shape, the filters of the list of workflow instances.
/// </summary>
public class WorkflowInstancesFiltersViewModel
{
    public WorkflowIndexOptions Options { get; set; }

    /// <summary>
    /// Whether the instances can be filtered by workflow, on the page that lists the ones of every workflow.
    /// </summary>
    public bool ShowWorkflowTypes { get; set; }
}
