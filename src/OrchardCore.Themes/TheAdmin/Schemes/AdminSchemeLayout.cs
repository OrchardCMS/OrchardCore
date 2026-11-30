namespace OrchardCore.Themes.TheAdmin.Schemes;

/// <summary>
/// The layout settings a scheme can carry: the maximum width of the admin's content. The editor, the stylesheet and the
/// validation of schemes all read them here.
/// </summary>
public static class AdminSchemeLayout
{
    /// <summary>
    /// The narrowest content width a scheme may set, in pixels.
    /// </summary>
    public const int MinContentWidth = 960;

    /// <summary>
    /// The widest content width a scheme may set, in pixels.
    /// </summary>
    public const int MaxContentWidth = 2560;

    /// <summary>
    /// The content widths the editor offers, in pixels, besides the full width.
    /// </summary>
    public static readonly IReadOnlyList<int> ContentWidths = [1140, 1320, 1600];

    /// <summary>
    /// The class of the top bar's full width toggle: hidden, and shown by the rules of a scheme that sets a content width.
    /// </summary>
    public const string ContentWidthToggleClass = "ta-content-width-toggle";

    /// <summary>
    /// Whether a content width is empty (the whole width) or in its range.
    /// </summary>
    public static bool IsValidContentWidth(int? value)
        => value is null || value is >= MinContentWidth and <= MaxContentWidth;
}
