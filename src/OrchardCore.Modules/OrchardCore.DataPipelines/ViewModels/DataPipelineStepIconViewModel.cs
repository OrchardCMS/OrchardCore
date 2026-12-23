using OrchardCore.DataPipelines.Steps;

namespace OrchardCore.DataPipelines.ViewModels;

/// <summary>
/// The model of the <c>DataPipelineStepIcon</c> shape, the icon of a type of step in the designer.
/// </summary>
public class DataPipelineStepIconViewModel
{
    /// <summary>
    /// The name of the type of step.
    /// </summary>
    public string StepType { get; set; }

    public DataPipelineStepCategory Category { get; set; }
}
