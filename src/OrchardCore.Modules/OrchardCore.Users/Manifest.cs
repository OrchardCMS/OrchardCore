using OrchardCore.Modules.Manifest;
using OrchardCore.Users;

[assembly: Module(
    Name = "Users",
    Author = ManifestConstants.OrchardCoreTeam,
    Website = ManifestConstants.OrchardCoreWebsite,
    Version = ManifestConstants.OrchardCoreVersion
)]

[assembly: Feature(
    Id = UserConstants.Features.Users,
    Name = "Users",
    Description = "The users module enables authentication UI and user management.",
    Dependencies =
    [
        "OrchardCore.Roles.Core",
    ],
    Category = "Security"
)]

[assembly: Feature(
    Id = UserConstants.Features.ExternalAuthentication,
    Name = "External Authentication",
    Description = "Provides a way to allow authentication using an external identity provider.",
    EnabledByDependencyOnly = true,
    Dependencies =
    [
        UserConstants.Features.Users,
    ],
    Category = "Security"
)]

[assembly: Feature(
    Id = "OrchardCore.Users.ChangeEmail",
    Name = "Users Change Email",
    Description = "The Change email feature allows users to change their email address.",
    Dependencies =
    [
        UserConstants.Features.Users,
    ],
    Category = "Security"
)]

[assembly: Feature(
    Id = UserConstants.Features.UserRegistration,
    Name = "Users Registration",
    Description = "The registration feature allows external users to sign up to the site and ask to confirm their email.",
    Dependencies =
    [
        UserConstants.Features.Users,
        "OrchardCore.Email",
    ],
    Category = "Security"
)]

[assembly: Feature(
    Id = UserConstants.Features.ResetPassword,
    Name = "Users Reset Password",
    Description = "The reset password feature allows users to reset their password.",
    Dependencies =
    [
        UserConstants.Features.Users,
        "OrchardCore.Email",
    ],
    Category = "Security"
)]

[assembly: Feature(
    Id = "OrchardCore.Users.TimeZone",
    Name = "User Time Zone",
    Description = "Provides a way to set the time zone per user.",
    Dependencies = [UserConstants.Features.Users],
    Category = "Settings"
)]

[assembly: Feature(
    Id = "OrchardCore.Users.Localization",
    Name = "User Localization",
    Description = "Provides a way to set the culture per user.",
    Dependencies =
    [
        UserConstants.Features.Users,
        "OrchardCore.Localization"
    ],
    Category = "Settings",
    Priority = "-1" // Added to avoid changing the order in the localization module.
)]

[assembly: Feature(
    Id = "OrchardCore.Users.CustomUserSettings",
    Name = "Custom User Settings",
    Description = "The custom user settings feature allows content types to become custom user settings.",
    Dependencies =
    [
        UserConstants.Features.Users,
        "OrchardCore.Contents",
    ],
    Category = "Settings"
)]

[assembly: Feature(
    Id = "OrchardCore.Users.AuditTrail",
    Name = "Users Audit Trail",
    Description = "The users audit trail feature allows logging of user events.",
    Dependencies =
    [
        UserConstants.Features.Users,
        "OrchardCore.AuditTrail",
    ],
    Category = "Security"
)]

[assembly: Feature(
    Id = "OrchardCore.Users.Authentication.CacheTicketStore",
    Name = "Users Authentication Ticket Store",
    Description = "Stores users authentication tickets on server in memory cache instead of cookies. If distributed cache feature is enabled it will store authentication tickets on distributed cache.",
    Dependencies = [UserConstants.Features.Users],
    Category = "Security"
)]

[assembly: Feature(
    Id = UserConstants.Features.UserSecurity,
    Name = "User Security",
    Description = "Provides the page where users manage their two-factor authentication and their passkeys.",
    Dependencies = [UserConstants.Features.Users],
    EnabledByDependencyOnly = true,
    Category = "Security"
)]

[assembly: Feature(
    Id = UserConstants.Features.TwoFactorAuthentication,
    Name = "Two-Factor Authentication Services",
    Description = "Provides Two-factor core services.",
    Dependencies =
    [
        UserConstants.Features.Users,
        UserConstants.Features.UserSecurity,
    ],
    EnabledByDependencyOnly = true,
    Category = "Security"
)]

[assembly: Feature(
    Id = UserConstants.Features.AuthenticatorApp,
    Name = "Two-Factor Authenticator App Method",
    Description = "Provides users a two-factor authentication method through any Authentication App.",
    Dependencies =
    [
        UserConstants.Features.Users,
        UserConstants.Features.TwoFactorAuthentication,
    ],
    Category = "Security"
)]

[assembly: Feature(
    Id = UserConstants.Features.EmailAuthenticator,
    Name = "Two-Factor Email Method",
    Description = "Provides users a two-factor authentication method through an Email service.",
    Dependencies =
    [
        UserConstants.Features.Users,
        UserConstants.Features.TwoFactorAuthentication,
        "OrchardCore.Liquid",
        "OrchardCore.Email",
    ],
    Category = "Security"
)]

[assembly: Feature(
    Id = UserConstants.Features.SmsAuthenticator,
    Name = "Two-Factor SMS Method",
    Description = "Provides users a two-factor authentication method through an SMS service.",
    Dependencies =
    [
        UserConstants.Features.Users,
        UserConstants.Features.TwoFactorAuthentication,
        "OrchardCore.Liquid",
        "OrchardCore.Sms",
    ],
    Category = "Security"
)]

[assembly: Feature(
    Id = UserConstants.Features.Passkeys,
    Name = "Passkeys",
    Description = "Lets users sign in with a passkey, and use it as a two-factor authentication method.",
    Dependencies =
    [
        UserConstants.Features.Users,
        UserConstants.Features.UserSecurity,
    ],
    Category = "Security"
)]

[assembly: FeatureVideo(UserConstants.Features.Users, "Users: Create, Edit, Disable and Delete Accounts", "https://www.youtube.com/watch?v=zuhO5OFcxmA")]
[assembly: FeatureVideo(UserConstants.Features.Users, "User Login Settings: Sign-In Options and Lockout", "https://www.youtube.com/watch?v=e5b3QRTfdO0")]
[assembly: FeatureVideo(UserConstants.Features.Users, "Password and Lockout Options: Configure ASP.NET Core Identity", "https://www.youtube.com/watch?v=nrdNWZz-wds")]
[assembly: FeatureVideo(UserConstants.Features.ExternalAuthentication, "External Login: Let Users Sign In With Other Accounts", "https://www.youtube.com/watch?v=rdvzMqmB2g8")]
[assembly: FeatureVideo("OrchardCore.Users.ChangeEmail", "Change Email: Let Users Update Their Email Address", "https://www.youtube.com/watch?v=v6h8bw8iS6w")]
[assembly: FeatureVideo(UserConstants.Features.UserRegistration, "User Registration: Let Visitors Create Accounts", "https://www.youtube.com/watch?v=bEGdevqvzPk")]
[assembly: FeatureVideo(UserConstants.Features.ResetPassword, "Reset Password: Let Users Recover Their Accounts", "https://www.youtube.com/watch?v=IN4Y8boTxd8")]
[assembly: FeatureVideo("OrchardCore.Users.TimeZone", "User Time Zone and Culture: Personal Preferences for Each User", "https://www.youtube.com/watch?v=nvVDJxqcTw4")]
[assembly: FeatureVideo("OrchardCore.Users.Localization", "User Time Zone and Culture: Personal Preferences for Each User", "https://www.youtube.com/watch?v=nvVDJxqcTw4")]
[assembly: FeatureVideo("OrchardCore.Users.CustomUserSettings", "Custom User Settings: Add Your Own Fields to User Profiles", "https://www.youtube.com/watch?v=kBhPHCNqQYY")]
[assembly: FeatureVideo("OrchardCore.Users.AuditTrail", "Audit Trail Settings: Events, Retention and User Events", "https://www.youtube.com/watch?v=USRg14mPtHI")]
[assembly: FeatureVideo("OrchardCore.Users.Authentication.CacheTicketStore", "Authentication Ticket Store: Keep Sign-In Tickets on the Server", "https://www.youtube.com/watch?v=X1TKmwKmo3g")]
