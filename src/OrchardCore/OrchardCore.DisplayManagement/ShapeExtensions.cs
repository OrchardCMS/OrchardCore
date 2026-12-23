using OrchardCore.DisplayManagement.Descriptors;

namespace OrchardCore.DisplayManagement;

public static class ShapeExtensions
{
    /// <summary>
    /// Places the items of a zone that are in no card in the specified one, so that a form is only made of cards.
    /// </summary>
    /// <param name="zone">The zone.</param>
    /// <param name="card">The card.</param>
    public static void GroupUngroupedItems(this Shape zone, GroupingMetadata card)
    {
        ArgumentNullException.ThrowIfNull(zone);

        foreach (var item in zone.Items)
        {
            if (!item.Card.HasValue)
            {
                item.Card = card;
            }
        }
    }
}
