using OrchardCore.Users.Models;

namespace OrchardCore.Users.ViewModels;

/// <summary>
/// The model of the <c>TemplateUserLostPassword</c> shape, the body of an email.
/// </summary>
public class LostPasswordViewModel
{
    public User User { get; set; }
    public string LostPasswordUrl { get; set; }
}
