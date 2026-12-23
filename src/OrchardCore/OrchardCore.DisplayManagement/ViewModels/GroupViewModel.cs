namespace OrchardCore.DisplayManagement.ViewModels;

/// <summary>
/// The model of the shapes that hold groups of shapes, for instance the cards of a tab.
/// </summary>
public class GroupViewModel
{
    /// <summary>
    /// Distinguishes the groups of several shapes in a page.
    /// </summary>
    public string Identifier { get; set; }
}

/// <summary>
/// The model of the container of the tabs, and of their navigation.
/// </summary>
public class GroupingsViewModel : GroupViewModel
{
    /// <summary>
    /// The shapes by group name.
    /// </summary>
    public IGrouping<string, Shape>[] Groupings { get; set; } = [];
}

/// <summary>
/// The model of a group, for instance a tab or a card.
/// </summary>
public class GroupingViewModel : GroupViewModel
{
    /// <summary>
    /// The shapes of the group.
    /// </summary>
    public IGrouping<string, Shape> Grouping { get; set; }

    /// <summary>
    /// Whether the group is rendered in a tab, which already frames it.
    /// </summary>
    public bool InTabPane { get; set; }
}
