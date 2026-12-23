namespace OrchardCore.Rules.ViewModels;

/// <summary>
/// The model of the <c>Condition_Thumbnail</c> shape, which renders a type of condition that can be added to a rule.
/// </summary>
public class ConditionThumbnailViewModel
{
    public ConditionThumbnailViewModel()
    {
    }

    public ConditionThumbnailViewModel(Condition condition)
    {
        Condition = condition;
    }

    /// <summary>
    /// The condition.
    /// </summary>
    public Condition Condition { get; set; }

    /// <summary>
    /// The URL of the page that adds the condition.
    /// </summary>
    public string TargetUrl { get; set; }
}
