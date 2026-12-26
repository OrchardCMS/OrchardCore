namespace OrchardCore.Lists.Models;

public enum ContentsStatus
{
    Published,
    Latest,
    Draft,
    Owner,
}

public class ContainedItemOptions
{
    public string DisplayText { get; set; }
    public ContentsStatus Status { get; set; } = ContentsStatus.Published;

    /// <summary>
    /// The name of the list part owning the items, or <see langword="null"/> for the items of all the list parts. The items
    /// that don't specify a list part belong to the one named <c>ListPart</c>.
    /// </summary>
    public string ListPartName { get; set; }
}
