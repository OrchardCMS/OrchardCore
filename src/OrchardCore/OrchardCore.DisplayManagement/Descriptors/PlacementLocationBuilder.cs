using System.ComponentModel;
using Microsoft.Extensions.Localization;
using OrchardCore.Localization;

namespace OrchardCore.DisplayManagement.Descriptors;

/// <summary>
/// A fluent builder for constructing placement location strings.
/// </summary>
/// <remarks>
/// <para>
/// Location strings follow the format: <c>[/]Zone:position#tab@group%card|column</c>.
/// This builder provides a type-safe alternative to manually constructing these strings.
/// </para>
/// <para>
/// The rendering hierarchy is: <strong>Zone → Tab → Card → Column</strong>.
/// Each level can have its own position that controls the ordering of groups at that level.
/// The shape's position within the zone is set via
/// <see cref="PlacementLocationBuilder.Zone(string, string)"/> and determines where
/// the shape appears relative to other shapes in the same zone.
/// </para>
/// <para>
/// A tab or card named by a <see cref="LocalizationSource"/> is shown with its translation, and keeps the untranslated
/// name as its identifier.
/// </para>
/// <example>
/// <code>
/// // Place in "Content" zone at position 5.
/// .Location(l => l.Zone("Content", "5"))
///
/// // Place in "Parameters" zone at position 5, inside the "Settings" tab (tab ordered first).
/// .Location(l => l.Zone("Parameters", "5").Tab("Settings", "1"))
///
/// // The same tab, shown with the translation of its name.
/// .Location(l => l.Zone("Parameters", "5").Tab(CommonLocalizationSources.Settings, "1"))
///
/// // Full nesting: zone → tab → card → column.
/// .Location(l => l
///     .Zone("Parameters", "5")
///     .Tab("Settings", "1")
///     .Card("Details", "2")
///     .Column("Left", "3", width: "9"))
/// </code>
/// </example>
/// </remarks>
public sealed class PlacementLocationBuilder
{
    private const string LocalizedNameMessage = "Name tabs and cards with a LocalizationSource instead of a LocalizedString, " +
        "so that their identifiers stay the same in every culture and their captions are translated when they are rendered.";

    private string _zone;
    private string _position;
    private string _tabName;
    private string _tabPosition;
    private LocalizationSource _tabDisplayName;
    private string _group;
    private string _cardName;
    private string _cardPosition;
    private LocalizationSource _cardDisplayName;
    private string _columnName;
    private string _columnPosition;
    private string _columnWidth;
    private bool _isLayoutZone;
    private bool _isDataOwned;
    private PlacementInfo _cachedPlacementInfo;

    /// <summary>
    /// Sets the target zone and the shape's position within that zone.
    /// </summary>
    /// <param name="zone">
    /// The zone name (e.g., <c>"Content"</c>, <c>"Parts"</c>).
    /// Multiple zone levels can be specified using dot notation (e.g., <c>"Content.Metadata"</c>).
    /// </param>
    /// <param name="position">
    /// Optional. The position of the shape within the zone. Controls rendering order
    /// among shapes in the same zone.
    /// <list type="bullet">
    /// <item>Compared numerically: <c>"2"</c> comes before <c>"10"</c>.</item>
    /// <item>Dot notation for sub-positions: <c>"1.5"</c> is between <c>"1"</c> and <c>"2"</c>.</item>
    /// <item><c>"before"</c> places the shape at the very beginning of the zone.</item>
    /// <item><c>"after"</c> places the shape at the very end of the zone.</item>
    /// <item>No position (default) is treated as <c>"0"</c>.</item>
    /// </list>
    /// </param>
    /// <returns>This builder instance for method chaining.</returns>
    public PlacementLocationBuilder Zone(string zone, string position = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(zone);
        _zone = zone;
        _position = position;
        _cachedPlacementInfo = null;
        return this;
    }

    /// <summary>
    /// Marks this placement as targeting a layout zone (prefixed with <c>/</c>).
    /// </summary>
    public PlacementLocationBuilder AsLayoutZone()
    {
        _isLayoutZone = true;
        _cachedPlacementInfo = null;
        return this;
    }

    /// <summary>
    /// Assigns a group to the shape.
    /// </summary>
    /// <param name="name">The group name (e.g., <c>"search"</c>).</param>
    public PlacementLocationBuilder Group(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        _group = name;
        _cachedPlacementInfo = null;
        return this;
    }

    /// <summary>
    /// Groups the shape into a tab. Tabs are the outermost grouping level.
    /// </summary>
    /// <remarks>
    /// The tab is shown with its name, untranslated. To translate it, name the tab with a
    /// <see cref="LocalizationSource"/>, with <see cref="Tab(LocalizationSource, string)"/>.
    /// </remarks>
    /// <param name="name">The tab name (e.g., <c>"Settings"</c>, <c>"Content"</c>).</param>
    /// <param name="position">
    /// Optional. The position of this tab relative to other tabs.
    /// All shapes in the same tab should use the same tab position value.
    /// </param>
    public PlacementLocationBuilder Tab(string name, string position = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        _tabName = name;
        _tabPosition = position;
        _tabDisplayName = null;
        _cachedPlacementInfo = null;
        return this;
    }

    /// <summary>
    /// Groups the shape into a tab named by an untranslated source, such as <see cref="CommonLocalizationSources.Settings"/>.
    /// </summary>
    /// <remarks>
    /// The value of the source is the name of the tab, which identifies it in placement rules and in its element id, in
    /// every culture. The tab is shown with the translation of the source in the current culture, when it is rendered.
    /// </remarks>
    /// <param name="name">The source of the tab name.</param>
    /// <param name="position">
    /// Optional. The position of this tab relative to other tabs.
    /// All shapes in the same tab should use the same tab position value.
    /// </param>
    public PlacementLocationBuilder Tab(LocalizationSource name, string position = null)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentException.ThrowIfNullOrEmpty(name.Value, nameof(name));
        _tabName = name.Value;
        _tabPosition = position;
        _tabDisplayName = name;
        _cachedPlacementInfo = null;
        return this;
    }

    /// <summary>
    /// Not supported: name the tab with a <see cref="LocalizationSource"/>, with
    /// <see cref="Tab(LocalizationSource, string)"/>.
    /// </summary>
    /// <remarks>
    /// A <see cref="LocalizedString"/> converts to its translation implicitly, so without this overload a call such as
    /// <c>.Tab(S["Settings"])</c> would name the tab with the translation, and its element id and the placement rules
    /// that name it would change with the culture.
    /// </remarks>
    // DO NOT REMOVE.
    //
    // This overload is intentionally marked Obsolete(error: true) to block
    // LocalizedString from binding to Tab(string) via its implicit conversion.
    // It is a compile-time safeguard, not a deprecated API.
    [Obsolete(LocalizedNameMessage, error: true)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public PlacementLocationBuilder Tab(LocalizedString name, string position = null)
        => throw new NotSupportedException(LocalizedNameMessage);

    /// <summary>
    /// Groups the shape into a card.
    /// </summary>
    /// <remarks>
    /// The card is shown with its name, untranslated. To translate it, name the card with a
    /// <see cref="LocalizationSource"/>, with <see cref="Card(LocalizationSource, string)"/>.
    /// </remarks>
    /// <param name="name">The card name (e.g., <c>"Details"</c>).</param>
    /// <param name="position">
    /// Optional. The position of this card relative to other cards.
    /// All shapes in the same card should use the same card position value.
    /// </param>
    public PlacementLocationBuilder Card(string name, string position = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        _cardName = name;
        _cardPosition = position;
        _cardDisplayName = null;
        _cachedPlacementInfo = null;
        return this;
    }

    /// <summary>
    /// Groups the shape into a card named by an untranslated source, such as <see cref="CommonLocalizationSources.General"/>.
    /// </summary>
    /// <remarks>
    /// The value of the source is the name of the card, which identifies it in placement rules and in its element ids,
    /// in every culture. The card is shown with the translation of the source in the current culture, when it is
    /// rendered.
    /// </remarks>
    /// <param name="name">The source of the card name.</param>
    /// <param name="position">
    /// Optional. The position of this card relative to other cards.
    /// All shapes in the same card should use the same card position value.
    /// </param>
    public PlacementLocationBuilder Card(LocalizationSource name, string position = null)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentException.ThrowIfNullOrEmpty(name.Value, nameof(name));
        _cardName = name.Value;
        _cardPosition = position;
        _cardDisplayName = name;
        _cachedPlacementInfo = null;
        return this;
    }

    /// <summary>
    /// Not supported: name the card with a <see cref="LocalizationSource"/>, with
    /// <see cref="Card(LocalizationSource, string)"/>.
    /// </summary>
    /// <remarks>
    /// A <see cref="LocalizedString"/> converts to its translation implicitly, so without this overload a call such as
    /// <c>.Card(S["Details"])</c> would name the card with the translation, and its element ids and the placement rules
    /// that name it would change with the culture.
    /// </remarks>
    // DO NOT REMOVE.
    //
    // This overload is intentionally marked Obsolete(error: true) to block
    // LocalizedString from binding to Card(string) via its implicit conversion.
    // It is a compile-time safeguard, not a deprecated API.
    [Obsolete(LocalizedNameMessage, error: true)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public PlacementLocationBuilder Card(LocalizedString name, string position = null)
        => throw new NotSupportedException(LocalizedNameMessage);

    /// <summary>
    /// Marks the tab and card names of this location as supplied by data, such as the name of a content type, rather
    /// than declared by the code.
    /// </summary>
    /// <remarks>
    /// The captions of these names are translated with data localization, under the
    /// <see cref="TabAndCardNames.DataLocalizationContext"/> context, and a data localization provider should list them.
    /// A data translation takes precedence over the translation of a <see cref="LocalizationSource"/> that names the same
    /// group.
    /// </remarks>
    public PlacementLocationBuilder AsDataOwned()
    {
        _isDataOwned = true;
        _cachedPlacementInfo = null;
        return this;
    }

    /// <summary>
    /// Groups the shape into a column.
    /// </summary>
    /// <param name="name">The column name (e.g., <c>"Left"</c>, <c>"Right"</c>).</param>
    /// <param name="position">
    /// Optional. The position of this column relative to other columns.
    /// All shapes in the same column should use the same column position value.
    /// </param>
    /// <param name="width">
    /// Optional. The Bootstrap grid column width (e.g., <c>"9"</c> for <c>col-md-9</c>,
    /// or <c>"lg-9"</c> for <c>col-lg-9</c>).
    /// </param>
    public PlacementLocationBuilder Column(string name, string position = null, string width = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        _columnName = name;
        _columnPosition = position;
        _columnWidth = width;
        _cachedPlacementInfo = null;
        return this;
    }

    /// <summary>
    /// Builds a <see cref="PlacementInfo"/> instance from the current builder state.
    /// </summary>
    /// <returns>A new <see cref="PlacementInfo"/> with the configured location.</returns>
    /// <exception cref="InvalidOperationException">Thrown when <see cref="Zone"/> has not been called.</exception>
    public PlacementInfo Build()
    {
        if (_cachedPlacementInfo != null)
        {
            return _cachedPlacementInfo;
        }

        if (string.IsNullOrEmpty(_zone))
        {
            throw new InvalidOperationException("Zone is required. Call Zone() before calling Build().");
        }

        // Create GroupingMetadata directly without string allocation.
        var tabGrouping = !string.IsNullOrEmpty(_tabName)
            ? new GroupingMetadata(_tabName, _tabPosition, width: null, _tabDisplayName, _isDataOwned)
            : GroupingMetadata.Empty;

        var cardGrouping = !string.IsNullOrEmpty(_cardName)
            ? new GroupingMetadata(_cardName, _cardPosition, width: null, _cardDisplayName, _isDataOwned)
            : GroupingMetadata.Empty;

        var columnGrouping = !string.IsNullOrEmpty(_columnName)
            ? new GroupingMetadata(_columnName, _columnPosition, _columnWidth)
            : GroupingMetadata.Empty;

        // Split zones only once - use the zone string directly if no dots.
        var zones = _zone.Contains('.')
            ? _zone.Split('.')
            : [_zone];

        // Use the internal constructor that doesn't require a location string.
        // The location string will be lazily computed by PlacementInfo.Location when needed.
        _cachedPlacementInfo = new PlacementInfo(
            source: null,
            shapeType: null,
            defaultPosition: null,
            alternates: null,
            wrappers: null,
            zones: zones,
            position: _position,
            tabGrouping: tabGrouping,
            group: _group,
            cardGrouping: cardGrouping,
            columnGrouping: columnGrouping,
            isLayoutZone: _isLayoutZone);

        return _cachedPlacementInfo;
    }

    /// <summary>
    /// Returns the placement location string.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when <see cref="Zone"/> has not been called.</exception>
    public override string ToString()
        => Build().Location;

    /// <summary>
    /// Implicit conversion to <see cref="PlacementInfo"/> for convenience.
    /// </summary>
    public static implicit operator PlacementInfo(PlacementLocationBuilder builder)
        => builder?.Build();

    /// <summary>
    /// Implicit conversion to string for convenience.
    /// </summary>
    public static implicit operator string(PlacementLocationBuilder builder)
        => builder?.ToString();
}
