using OrchardCore.Admin;
using OrchardCore.DisplayManagement;
using OrchardCore.Users.Models;

namespace OrchardCore.Users.ViewModels;

public class UsersIndexViewModel
{
    /// <summary>
    /// The queried users on this page, before their row shapes are built.
    /// </summary>
    public IList<User> Users { get; set; }
    public UserIndexOptions Options { get; set; } = new UserIndexOptions();
    public Shape Pager { get; set; }
    public Shape Header { get; set; }

    /// <summary>
    /// The data context for rendering <see cref="Users"/>, <see cref="Header"/> and <see cref="Pager"/> with the configured layout.
    /// </summary>
    public AdminListContext List { get; set; }
}

public class UserEntry
{
    public Shape Shape { get; set; }
    public string UserId { get; set; }
}
