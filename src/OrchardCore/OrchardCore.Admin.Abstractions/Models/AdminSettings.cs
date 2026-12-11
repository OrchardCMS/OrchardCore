using System.ComponentModel;

namespace OrchardCore.Admin.Models;

public class AdminSettings
{
    [DefaultValue(true)]
    public bool DisplayThemeToggler { get; set; } = true;

    public bool DisplayMenuFilter { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the quick navigation palette (Ctrl+K / Cmd+K) is displayed in the admin navbar.
    /// </summary>
    [DefaultValue(true)]
    public bool DisplayQuickNavigation { get; set; } = true;

    public bool DisplayNewMenu { get; set; }

    [DefaultValue(true)]
    public bool DisplayTitlesInTopbar { get; set; } = true;

    [DefaultValue(true)]
    public bool ShowBreadcrumb { get; set; } = true;

    /// <summary>
    /// Gets or sets how the sections of the admin menu open and close. Defaults to
    /// <see cref="AdminMenuBehavior.Focused"/>.
    /// </summary>
    public AdminMenuBehavior MenuBehavior { get; set; }

    /// <summary>
    /// The layout used to render admin lists, e.g. <see cref="AdminListLayout.List"/> or <see cref="AdminListLayout.Grid"/>.
    /// When null, <see cref="AdminListOptions.DefaultLayout"/> is used.
    /// </summary>
    public AdminListLayout? ListLayout { get; set; }

    /// <summary>
    /// The layout of the admin actions, either <see cref="AdminListActionsLayout.Buttons"/> or <see cref="AdminListActionsLayout.Menu"/>.
    /// It applies to the row actions of admin lists and to the secondary actions of the bottom action bar of edit pages.
    /// When null, <see cref="AdminListOptions.DefaultActionsLayout"/> is used.
    /// </summary>
    public AdminListActionsLayout? ActionsLayout { get; set; }

    /// <summary>
    /// Whether a list shows a selector letting the user render it with another layout. The choice is kept in a
    /// cookie, per list, and only applies to that user. When this is off, every list uses
    /// <see cref="ListLayout"/>. It is on by default.
    /// </summary>
    public bool AllowUserListLayoutSelection { get; set; } = true;

    /// <summary>
    /// The auto-dismiss delay, in milliseconds, of the success notifications that do not set their own delay.
    /// <c>0</c> keeps them displayed until the user closes them. When null, the <c>SuccessDismissalMilliseconds</c>
    /// value of the <c>Notifier</c> configuration section is used.
    /// </summary>
    public int? SuccessNotificationDismissalMilliseconds { get; set; }
}
