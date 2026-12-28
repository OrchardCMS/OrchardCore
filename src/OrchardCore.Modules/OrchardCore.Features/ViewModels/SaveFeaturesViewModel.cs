namespace OrchardCore.Features.ViewModels;

/// <summary>
/// The changes posted by the features page: the switches turned on and off since the page was loaded.
/// </summary>
public class SaveFeaturesViewModel
{
    /// <summary>
    /// The ids of the features to enable, with the features they depend on.
    /// </summary>
    public string[] EnableIds { get; set; } = [];

    /// <summary>
    /// The ids of the features to disable, with the enabled features depending on them.
    /// </summary>
    public string[] DisableIds { get; set; } = [];
}
