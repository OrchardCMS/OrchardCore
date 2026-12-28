using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using OrchardCore.AuditTrail.Services.Models;

namespace OrchardCore.Users.AuditTrail.Services;

public sealed class UserAuditTrailEventConfiguration : IConfigureOptions<AuditTrailOptions>
{
    [Obsolete($"Use {nameof(CategoryName)} for clarity.")]
    public const string User = CategoryName;
    public const string CategoryName = "User";

    public const string Registered = nameof(Registered);
    public const string LoggedIn = nameof(LoggedIn);
    public const string LogInFailed = nameof(LogInFailed);
    public const string LogInIsLockedOut = nameof(LogInIsLockedOut);
    public const string Enabled = nameof(Enabled);
    public const string Disabled = nameof(Disabled);
    public const string Created = nameof(Created);
    public const string Updated = nameof(Updated);
    public const string Deleted = nameof(Deleted);
    public const string Confirmed = nameof(Confirmed);

    public void Configure(AuditTrailOptions options)
    {
        options.For<UserAuditTrailEventConfiguration>(CategoryName, S => S["User"])
            .WithEvent(LoggedIn, S => S["Logged in"], S => S["A user was successfully logged in."], true)
            .WithEvent(LogInFailed, S => S["Login failed"], S => S["An attempt to log in failed."], false) // Intentionally not enabled by default.
            .WithEvent(LogInIsLockedOut, S => S["Login account locked"], S => S["An attempt to log in failed because the user is locked out."], true)
            .WithEvent(Enabled, S => S.Note("Past audit event indicating that a user was enabled; not a current-state badge.")["Enabled"], S => S["A user was enabled."], true)
            .WithEvent(Disabled, S => S.Note("Past audit event indicating that a user was disabled; not a current-state badge.")["Disabled"], S => S["A user was disabled."], true)
            .WithEvent(Created, S => S["Created"], S => S["A user was created."], true)
            .WithEvent(Updated, S => S["Updated"], S => S["A user was updated."], true)
            .WithEvent(Deleted, S => S["Deleted"], S => S["A user was deleted."], true)
            .WithEvent(Confirmed, S => S["Confirmed"], S => S["A user was confirmed."], true);
    }
}
