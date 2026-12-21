using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.Modules;
using OrchardCore.Settings;
using OrchardCore.Users.Events;
using OrchardCore.Users.Handlers;
using OrchardCore.Users.Models;

namespace OrchardCore.Users.Services;

/// <summary>
/// Implements <see cref="IUserService"/> by using the ASP.NET Core Identity packages.
/// </summary>
public sealed class UserService : IUserService
{
    private readonly SignInManager<IUser> _signInManager;
    private readonly UserManager<IUser> _userManager;
    private readonly IdentityOptions _identityOptions;
    private readonly IOptionsMonitor<RegistrationOptions> _registrationOptions;
    private readonly IEnumerable<IPasswordRecoveryFormEvents> _passwordRecoveryFormEvents;
    private readonly IEnumerable<IRegistrationFormEvents> _registrationFormEvents;
    private readonly ISiteService _siteService;
    private readonly IEnumerable<IUserEventHandler> _handlers;
    private readonly PasswordTimingNormalizationService _timingNormalization;
    private readonly ILogger _logger;

    internal readonly IStringLocalizer S;

    public UserService(
        SignInManager<IUser> signInManager,
        UserManager<IUser> userManager,
        IOptions<IdentityOptions> identityOptions,
        IEnumerable<IPasswordRecoveryFormEvents> passwordRecoveryFormEvents,
        IEnumerable<IRegistrationFormEvents> registrationFormEvents,
        IOptionsMonitor<RegistrationOptions> registrationOptions,
        ISiteService siteService,
        IEnumerable<IUserEventHandler> handlers,
        PasswordTimingNormalizationService timingNormalization,
        ILogger<UserService> logger,
        IStringLocalizer<UserService> stringLocalizer)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _identityOptions = identityOptions.Value;
        _registrationOptions = registrationOptions;
        _passwordRecoveryFormEvents = passwordRecoveryFormEvents;
        _registrationFormEvents = registrationFormEvents;
        _siteService = siteService;
        _handlers = handlers;
        _timingNormalization = timingNormalization;
        _logger = logger;
        S = stringLocalizer;
    }

    public async Task<IUser> AuthenticateAsync(string usernameOrEmail, string password, Action<string, string> reportError)
    {
        var disableLocalLogin = (await _siteService.GetSettingsAsync<LoginSettings>()).DisableLocalLogin;

        if (disableLocalLogin)
        {
            reportError(string.Empty, S["Local login is disabled."]);
            return null;
        }

        if (string.IsNullOrWhiteSpace(usernameOrEmail))
        {
            reportError("Username", S["A user name is required."]);
            return null;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            reportError("Password", S["A password is required."]);
            return null;
        }

        var user = await GetUserAsync(usernameOrEmail);
        if (user == null)
        {
            // Perform a dummy hash verification so the response time is
            // indistinguishable from a real password check, preventing
            // username enumeration via timing analysis.
            _timingNormalization.NormalizeResponseTime();

            reportError(string.Empty, S["The specified username/password combination is invalid."]);
            return null;
        }

        var result = await _signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            reportError(string.Empty, S["The user is locked out."]);
            return null;
        }
        else if (result.IsNotAllowed)
        {
            reportError(string.Empty, S["The specified user is not allowed to sign in."]);
            return null;
        }
        else if (result.RequiresTwoFactor)
        {
            reportError(string.Empty, S["The specified user is not allowed to sign in using password authentication."]);
            return null;
        }
        else if (!result.Succeeded)
        {
            reportError(string.Empty, S["The specified username/password combination is invalid."]);
            return null;
        }

        if (user is User u && !u.IsEnabled)
        {
            reportError(string.Empty, S["The specified user is not allowed to sign in."]);

            return null;
        }

        return user;
    }

    public async Task<IUser> CreateUserAsync(IUser user, string password, Action<string, string> reportError)
    {
        if (user is not User newUser)
        {
            throw new ArgumentException("Expected a User instance.", nameof(user));
        }

        var hasPassword = !string.IsNullOrWhiteSpace(password);

        // Accounts can be created with no password.
        var identityResult = hasPassword
            ? await _userManager.CreateAsync(user, password)
            : await _userManager.CreateAsync(user);

        if (!identityResult.Succeeded)
        {
            if (hasPassword)
            {
                _logger.LogInformation("Unable to create a new account with password.");
            }
            else
            {
                _logger.LogInformation("Unable to create a new account with no password.");
            }

            ProcessValidationErrors(identityResult.Errors, newUser, reportError);

            return null;
        }

        if (hasPassword)
        {
            _logger.LogInformation("User created a new account with password.");
        }
        else
        {
            _logger.LogInformation("User created a new account with no password.");
        }

        return user;
    }

    public async Task<bool> ChangeEmailAsync(IUser user, string newEmail, Action<string, string> reportError)
    {
        var token = await _userManager.GenerateChangeEmailTokenAsync(user, newEmail);
        var identityResult = await _userManager.ChangeEmailAsync(user, newEmail, token);

        if (!identityResult.Succeeded)
        {
            ProcessValidationErrors(identityResult.Errors, (User)user, reportError);
        }

        return identityResult.Succeeded;
    }

    public async Task<bool> ChangePasswordAsync(IUser user, string currentPassword, string newPassword, Action<string, string> reportError)
    {
        var identityResult = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);

        if (!identityResult.Succeeded)
        {
            ProcessValidationErrors(identityResult.Errors, (User)user, reportError);
        }

        return identityResult.Succeeded;
    }

    public Task<IUser> GetAuthenticatedUserAsync(ClaimsPrincipal principal)
    {
        if (principal == null)
        {
            return Task.FromResult<IUser>(null);
        }

        return _userManager.GetUserAsync(principal);
    }

    public async Task<IUser> GetForgotPasswordUserAsync(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return null;
        }

        var user = await GetUserAsync(userId);

        if (user == null)
        {
            return null;
        }

        if (user is User u)
        {
            u.ResetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
        }

        return user;
    }

    public async Task<bool> ResetPasswordAsync(string usernameOrEmail, string resetToken, string newPassword, Action<string, string> reportError)
    {
        var result = true;
        if (string.IsNullOrWhiteSpace(usernameOrEmail))
        {
            reportError(nameof(ResetPasswordForm.UsernameOrEmail), S["A username or email address is required."]);
            result = false;
        }

        if (string.IsNullOrWhiteSpace(newPassword))
        {
            reportError(nameof(ResetPasswordForm.NewPassword), S["A password is required."]);
            result = false;
        }

        if (string.IsNullOrWhiteSpace(resetToken))
        {
            reportError(nameof(ResetPasswordForm.ResetToken), S["A token is required."]);
            result = false;
        }

        if (!result)
        {
            return result;
        }

        var user = await GetUserAsync(usernameOrEmail) as User;

        if (user == null)
        {
            return false;
        }

        var identityResult = await _userManager.ResetPasswordAsync(user, resetToken, newPassword);

        if (!identityResult.Succeeded)
        {
            ProcessValidationErrors(identityResult.Errors, user, reportError);
        }

        if (identityResult.Succeeded)
        {
            var context = new PasswordRecoveryContext(user);

            await _passwordRecoveryFormEvents.InvokeAsync((handler, context) => handler.PasswordResetAsync(context), context, _logger);
        }

        return identityResult.Succeeded;
    }

    public Task<ClaimsPrincipal> CreatePrincipalAsync(IUser user)
    {
        if (user == null)
        {
            return Task.FromResult<ClaimsPrincipal>(null);
        }

        return _signInManager.CreateUserPrincipalAsync(user);
    }

    public async Task<IUser> GetUserAsync(string usernameOrEmail)
    {
        var user = await _userManager.FindByNameAsync(usernameOrEmail);

        if (user is null && _identityOptions.User.RequireUniqueEmail)
        {
            user = await _userManager.FindByEmailAsync(usernameOrEmail);
        }

        return user;
    }

    public Task<IUser> GetUserByUniqueIdAsync(string userId)
        => _userManager.FindByIdAsync(userId);

    public void ProcessValidationErrors(IEnumerable<IdentityError> errors, User user, Action<string, string> reportError)
    {
        foreach (var error in errors)
        {
            switch (error.Code)
            {
                // Password.
                case "PasswordRequiresDigit":
                    reportError("Password", S["Passwords must have at least one digit character ('0'-'9')."]);
                    break;
                case "PasswordRequiresLower":
                    reportError("Password", S["Passwords must have at least one lowercase character ('a'-'z')."]);
                    break;
                case "PasswordRequiresUpper":
                    reportError("Password", S["Passwords must have at least one uppercase character ('A'-'Z')."]);
                    break;
                case "PasswordRequiresNonAlphanumeric":
                    reportError("Password", S["Passwords must have at least one non-letter or digit character."]);
                    break;
                case "PasswordTooShort":
                    reportError("Password", S["Passwords must be at least {0} characters.", _identityOptions.Password.RequiredLength]);
                    break;
                case "PasswordRequiresUniqueChars":
                    reportError("Password", S["Passwords must contain at least {0} unique characters.", _identityOptions.Password.RequiredUniqueChars]);
                    break;

                // CurrentPassword.
                case "PasswordMismatch":
                    reportError("CurrentPassword", S["Incorrect password."]);
                    break;

                // User name.
                case "InvalidUserName":
                    reportError("UserName", S["User name '{0}' is invalid and can only contain letters or digits.", user.UserName]);
                    break;
                case "DuplicateUserName":
                    reportError("UserName", S["User name '{0}' is already used.", user.UserName]);
                    break;

                // Email.
                case "DuplicateEmail":
                    reportError("Email", S["Email '{0}' is already used.", user.Email]);
                    break;
                case "InvalidEmail":
                    reportError("Email", S["Email '{0}' is invalid.", user.Email]);
                    break;
                case "InvalidToken":
                    reportError(string.Empty, S["The reset token is invalid. Please request a new token."]);
                    break;
                default:
                    reportError(string.Empty, S["Unexpected error: '{0}'.", error.Code]);
                    break;
            }
        }
    }

    public async Task<IUser> RegisterAsync(RegisterUserForm model, Action<string, string> reportError)
    {
        var registrationOptions = _registrationOptions.CurrentValue;

        var hasValidationErrors = false;

        await _registrationFormEvents.InvokeAsync((e, report) => e.RegistrationValidationAsync((key, message) =>
        {
            hasValidationErrors = true;
            report(key, message);
        }), reportError, _logger);

        // A registration rejected by a validation handler must not create the user.
        if (hasValidationErrors)
        {
            return null;
        }

        var user = await CreateUserAsync(new User
        {
            UserName = model.UserName,
            Email = model.Email,
            EmailConfirmed = !registrationOptions.UsersMustValidateEmail,
            IsEnabled = !registrationOptions.UsersAreModerated,
        }, model.Password, reportError);

        if (user == null)
        {
            return null;
        }

        var context = new UserRegisteringContext(user);

        await _registrationFormEvents.InvokeAsync((e, ctx) => e.RegisteringAsync(ctx), context, _logger);

        if (!context.CancelSignIn)
        {
            await _signInManager.SignInAsync(user, isPersistent: false);
        }

        await _registrationFormEvents.InvokeAsync((e, user) => e.RegisteredAsync(user), user, _logger);

        return user;
    }

    /// <inheritdoc/>
    public async Task<bool> EnableAsync(IUser user)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (user is User u)
        {
            if (u.IsEnabled)
            {
                return true;
            }

            u.IsEnabled = true;
        }

        var result = await _userManager.UpdateAsync(user);

        if (result.Succeeded)
        {
            var userContext = new UserContext(user);
            await _handlers.InvokeAsync((handler, context) => handler.EnabledAsync(context), userContext, _logger);
        }

        return result.Succeeded;
    }

    /// <inheritdoc/>
    public async Task<bool> DisableAsync(IUser user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var enabledUsersOfAdminRole = (await _userManager.GetUsersInRoleAsync(OrchardCoreConstants.Roles.Administrator))
            .Cast<User>()
            .Where(user => user.IsEnabled)
            .Take(2)
            .ToList();

        if (enabledUsersOfAdminRole.Count == 1 && user.UserName == enabledUsersOfAdminRole.First().UserName)
        {
            return false;
        }

        if (user is User u)
        {
            if (!u.IsEnabled)
            {
                return true;
            }

            u.IsEnabled = false;
        }

        var result = await _userManager.UpdateAsync(user);

        if (result.Succeeded)
        {
            var userContext = new UserContext(user);
            await _handlers.InvokeAsync((handler, context) => handler.DisabledAsync(context), userContext, _logger);
        }

        return result.Succeeded;
    }

    /// <inheritdoc/>
    public async Task<IList<IUser>> GetUsersWithoutRolesAsync()
    {
        // Users without any role are indexed under the 'Authenticated' role name, like the users explicitly
        // assigned to that role, which are filtered out below.
        var users = await _userManager.GetUsersInRoleAsync(OrchardCoreConstants.Roles.Authenticated);

        var usersWithoutRoles = new List<IUser>();

        foreach (var user in users)
        {
            if ((await _userManager.GetRolesAsync(user)).Count == 0)
            {
                usersWithoutRoles.Add(user);
            }
        }

        return usersWithoutRoles;
    }
}
