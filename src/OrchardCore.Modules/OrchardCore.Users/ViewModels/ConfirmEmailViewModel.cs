
namespace OrchardCore.Users.ViewModels;

/// <summary>
/// The model of the <c>TemplateUserConfirmEmail</c> shape, the body of an email.
/// </summary>
public class ConfirmEmailViewModel
{
    public IUser User { get; set; }
    public string ConfirmEmailUrl { get; set; }
}
