using System.ComponentModel;

namespace OrchardCore.Users.Models;

/// <summary>
/// The settings of the phone number of the users, edited with the login settings.
/// </summary>
public class PhoneLoginSettings
{
    /// <summary>
    /// Gets or sets whether users can change their phone number.
    /// </summary>
    [DefaultValue(true)]
    public bool AllowChangingPhoneNumber { get; set; } = true;
}
