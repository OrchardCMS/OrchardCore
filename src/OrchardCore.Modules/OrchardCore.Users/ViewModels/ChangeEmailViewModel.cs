using System.ComponentModel.DataAnnotations;

namespace OrchardCore.Users.ViewModels;

public class ChangeEmailViewModel
{
    [Required(ErrorMessage = "Email is required.")]
    [Email.EmailAddress(ErrorMessage = "Invalid email.")]
    public string Email { get; set; }
}
