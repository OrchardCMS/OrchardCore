using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement.Shapes;
using OrchardCore.Localization;
using OrchardCore.Localization.Data;

namespace OrchardCore.DisplayManagement.Descriptors;

/// <summary>
/// The names of the tabs and cards that placement groups shapes into, and their captions.
/// </summary>
/// <remarks>
/// <para>
/// A name is the identifier of its group, in placement rules and in the generated element ids, so only its caption is
/// translated, in the current culture, when the group is rendered:
/// </para>
/// <list type="number">
/// <item>
/// When a shape of the group is placed with a name supplied by data, such as by a placement rule (see
/// <see cref="GroupingMetadata.IsDataOwned"/>), and the name has a data localization translation under the
/// <see cref="DataLocalizationContext"/> context, the group is shown with this translation.
/// </item>
/// <item>
/// Otherwise, when a driver names the group with a <see cref="LocalizationSource"/>, the group is shown with the
/// translation of the source. Drivers that contribute to the same group should share its source. When they don't, the
/// source whose type name, then value, comes first in ordinal order is used, whatever the order of the shapes.
/// </item>
/// <item>
/// Otherwise, the group is shown with its name, untranslated, except the <see cref="Default"/> group of the shapes that
/// are placed in no tab or card, which is shown with the translation of <see cref="CommonLocalizationSources.Content"/>.
/// </item>
/// </list>
/// </remarks>
public static class TabAndCardNames
{
    /// <summary>
    /// The data localization context of the tab and card names supplied by data.
    /// </summary>
    public const string DataLocalizationContext = "Tabs and Cards";

    /// <summary>
    /// The name of the group of the shapes that are placed in no tab or card.
    /// </summary>
    public const string Default = "Content";

    /// <summary>
    /// Gets the tab and card names of a placement location, such as <c>Parts:1#Settings;2%Details</c>.
    /// </summary>
    /// <param name="location">The placement location.</param>
    /// <returns>The tab name, then the card name, of those the location has.</returns>
    public static IEnumerable<string> FromLocation(string location)
    {
        var placement = PlacementInfo.FromLocation(location);
        if (placement is null)
        {
            yield break;
        }

        if (placement.Tab.HasValue)
        {
            yield return placement.Tab.Name;
        }

        if (placement.Card.HasValue)
        {
            yield return placement.Card.Name;
        }
    }

    /// <summary>
    /// Gets the caption of a tab in the current culture.
    /// </summary>
    /// <param name="tab">The shapes of the tab, keyed by its name.</param>
    /// <param name="localizerFactory">The string localizer factory that translates the sources of the names.</param>
    /// <param name="dataLocalizer">The data localizer that translates the names supplied by data.</param>
    public static string GetTabCaption(IGrouping<string, object> tab, IStringLocalizerFactory localizerFactory, IDataLocalizer dataLocalizer)
        => GetCaption(tab, static metadata => metadata.TabGrouping, localizerFactory, dataLocalizer);

    /// <summary>
    /// Gets the caption of a card in the current culture.
    /// </summary>
    /// <param name="card">The shapes of the card, keyed by its name.</param>
    /// <param name="localizerFactory">The string localizer factory that translates the sources of the names.</param>
    /// <param name="dataLocalizer">The data localizer that translates the names supplied by data.</param>
    public static string GetCardCaption(IGrouping<string, object> card, IStringLocalizerFactory localizerFactory, IDataLocalizer dataLocalizer)
        => GetCaption(card, static metadata => metadata.CardGrouping, localizerFactory, dataLocalizer);

    private static string GetCaption(
        IGrouping<string, object> grouping,
        Func<ShapeMetadata, GroupingMetadata> select,
        IStringLocalizerFactory localizerFactory,
        IDataLocalizer dataLocalizer)
    {
        ArgumentNullException.ThrowIfNull(grouping);
        ArgumentNullException.ThrowIfNull(localizerFactory);
        ArgumentNullException.ThrowIfNull(dataLocalizer);

        var isDataOwned = false;
        LocalizationSource source = null;

        foreach (var item in grouping)
        {
            if (item is not IShape shape)
            {
                continue;
            }

            var metadata = select(shape.Metadata);

            isDataOwned |= metadata.IsDataOwned;

            if (metadata.LocalizationSource is { } candidate && (source is null || Compare(candidate, source) < 0))
            {
                source = candidate;
            }
        }

        if (isDataOwned)
        {
            var translation = dataLocalizer[grouping.Key, DataLocalizationContext];

            if (!translation.ResourceNotFound)
            {
                return translation.Value;
            }
        }

        if (source is null && grouping.Key == Default)
        {
            source = CommonLocalizationSources.Content;
        }

        return source is null ? grouping.Key : localizerFactory.Localize(source).Value;
    }

    private static int Compare(LocalizationSource x, LocalizationSource y)
    {
        var result = string.CompareOrdinal(x.Type?.FullName, y.Type?.FullName);

        return result != 0 ? result : string.CompareOrdinal(x.Value, y.Value);
    }
}
