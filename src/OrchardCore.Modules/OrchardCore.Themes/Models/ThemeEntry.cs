using OrchardCore.DisplayManagement.Manifest;
using OrchardCore.Environment.Extensions;

namespace OrchardCore.Themes.Models;

/// <summary>
/// Represents a theme.
/// </summary>
public class ThemeEntry
{
    /// <summary>
    /// Default constructor.
    /// </summary>
    public ThemeEntry()
    {
        Notifications = [];
    }

    /// <summary>
    /// Instantiates a theme based on an extension info.
    /// </summary>
    /// <param name="extensionInfo">The extension info.</param>
    public ThemeEntry(IExtensionInfo extensionInfo)
    {
        Extension = extensionInfo;

        var baseTheme = (extensionInfo?.Manifest?.ModuleInfo as ThemeAttribute)?.BaseTheme;
        BaseTheme = string.IsNullOrWhiteSpace(baseTheme) ? null : baseTheme;
    }

    /// <summary>
    /// The theme's extension info.
    /// </summary>
    public IExtensionInfo Extension { get; set; }

    /// <summary>
    /// The id of the theme this theme is built on (<c>BaseTheme</c> in its manifest), or <see langword="null"/> when it
    /// has none, e.g. "TheAdmin" for an admin theme built on TheAdmin.
    /// </summary>
    public string BaseTheme { get; set; }

    /// <summary>
    /// Boolean value indicating whether the theme is enabled.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Boolean value indicating whether the theme needs a data update / migration.
    /// </summary>
    public bool NeedsUpdate { get; set; }

    /// <summary>
    /// Boolean value indicating if the module needs a version update.
    /// </summary>
    public bool NeedsVersionUpdate { get; set; }

    /// <summary>
    /// Boolean value indicating if the feature was recently installed.
    /// </summary>
    public bool IsRecentlyInstalled { get; set; }

    /// <summary>
    /// Boolean value indicating if the theme can be uninstalled.
    /// </summary>
    public bool CanUninstall { get; set; }

    /// <summary>
    /// List of theme notifications.
    /// </summary>
    public List<string> Notifications { get; set; }

    /// <summary>
    /// The theme's name.
    /// </summary>
    public string Name { get { return Extension.Manifest.Name; } }

    /// <summary>
    /// Boolean value indicating whether this is an admin theme.
    /// </summary>
    public bool IsAdmin { get; set; }

    /// <summary>
    /// Boolean value indicating whether this is the current theme.
    /// </summary>
    public bool IsCurrent { get; set; }
}
