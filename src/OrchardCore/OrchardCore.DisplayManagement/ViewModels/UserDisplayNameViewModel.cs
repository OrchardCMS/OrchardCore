namespace OrchardCore.DisplayManagement.ViewModels;

/// <summary>
/// The model of the <c>UserDisplayName</c> shape, that renders the name of a user.
/// </summary>
public class UserDisplayNameViewModel
{
    /// <summary>
    /// The user name.
    /// </summary>
    public string UserName { get; set; }

    /// <summary>
    /// What the user is for the item they are displayed with, for instance <c>Author</c>.
    /// </summary>
    public string Title { get; set; }
}
