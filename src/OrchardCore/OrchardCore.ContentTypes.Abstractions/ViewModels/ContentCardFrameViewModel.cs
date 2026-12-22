using OrchardCore.DisplayManagement;

namespace OrchardCore.ContentTypes.ViewModels;

/// <summary>
/// The model of the <c>ContentCard_Frame</c> shape, which renders the element around a card.
/// </summary>
public class ContentCardFrameViewModel
{
    /// <summary>
    /// The model of the card.
    /// </summary>
    public ContentCardViewModel Card { get; set; }

    /// <summary>
    /// The shape that renders the card.
    /// </summary>
    public Shape ChildContent { get; set; }

    /// <summary>
    /// The number of columns of the card, from 1 to 12, or <see langword="null"/> when its collection has no columns.
    /// </summary>
    public int? ColumnSize { get; set; }
}
