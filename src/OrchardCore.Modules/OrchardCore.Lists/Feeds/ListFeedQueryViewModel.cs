namespace OrchardCore.Lists.Feeds;

public class ListFeedQueryViewModel
{
    public string ContentItemId { get; set; }

    /// <summary>
    /// The name of the list part, or <see langword="null"/> for the one that isn't a named part.
    /// </summary>
    public string PartName { get; set; }
}
