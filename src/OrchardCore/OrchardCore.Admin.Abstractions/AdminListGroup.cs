using System.Collections;

namespace OrchardCore.Admin;

/// <summary>
/// A contiguous group of the items of a page.
/// </summary>
public sealed class AdminListGroup
{
    /// <summary>
    /// The stable, culture-independent identity of the group.
    /// </summary>
    public string Key { get; set; }

    /// <summary>
    /// The plain-text heading, encoded by the group header template.
    /// </summary>
    public string Title { get; set; }

    /// <summary>
    /// The source items, in display order.
    /// </summary>
    public IEnumerable Source { get; set; }
}
