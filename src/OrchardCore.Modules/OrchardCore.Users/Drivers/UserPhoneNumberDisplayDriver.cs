using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Mvc.ModelBinding;
using OrchardCore.Settings;
using OrchardCore.Users.Models;
using OrchardCore.Users.ViewModels;

namespace OrchardCore.Users.Drivers;

internal sealed class UserPhoneNumberDisplayDriver : DisplayDriver<User>
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IAuthorizationService _authorizationService;
    private readonly IPhoneFormatValidator _phoneFormatValidator;
    private readonly ISiteService _siteService;

    public UserPhoneNumberDisplayDriver(
        IHttpContextAccessor httpContextAccessor,
        IAuthorizationService authorizationService,
        IPhoneFormatValidator phoneFormatValidator,
        ISiteService siteService)
    {
        _httpContextAccessor = httpContextAccessor;
        _authorizationService = authorizationService;
        _phoneFormatValidator = phoneFormatValidator;
        _siteService = siteService;
    }

    public override async Task<IDisplayResult> EditAsync(User user, BuildEditorContext context)
    {
        if (!await _authorizationService.AuthorizeAsync(_httpContextAccessor.HttpContext.User, UsersPermissions.EditUsers, user))
        {
            return null;
        }

        var allowEditing = await CanEditPhoneNumberAsync(user, context);

        return Initialize<EditUserPhoneNumberViewModel>("UserPhoneNumber_Edit", model =>
        {
            model.PhoneNumber = user.PhoneNumber;
            model.PhoneNumberConfirmed = user.PhoneNumberConfirmed;
            model.AllowEditing = allowEditing;
        }).Location(l => l.Zone("Content", "1.3").Card(UsersLocalizationSources.Account, "10"));
    }

    public override async Task<IDisplayResult> UpdateAsync(User user, UpdateEditorContext context)
    {
        if (!await _authorizationService.AuthorizeAsync(_httpContextAccessor.HttpContext.User, UsersPermissions.EditUsers, user))
        {
            return null;
        }

        var model = new EditUserPhoneNumberViewModel();

        if (await CanEditPhoneNumberAsync(user, context) && await context.Updater.TryUpdateModelAsync(model, Prefix))
        {
            if (string.IsNullOrEmpty(model.PhoneNumber))
            {
                user.PhoneNumber = model.PhoneNumber;
            }
            else
            {
                var result = _phoneFormatValidator.ValidateWithCurrentRegion(model.PhoneNumber);

                if (result.Succeeded)
                {
                    user.PhoneNumber = result.Value.E164Number;
                }
                else
                {
                    foreach (var error in result.Errors)
                    {
                        context.Updater.ModelState.AddModelError(Prefix, nameof(model.PhoneNumber), error.Message);
                    }
                }
            }
        }

        return await EditAsync(user, context);
    }

    private async Task<bool> CanEditPhoneNumberAsync(User user, BuildEditorContext context)
    {
        if (context.IsNew)
        {
            return true;
        }

        var settings = await _siteService.GetSettingsAsync<PhoneLoginSettings>();

        return settings.AllowChangingPhoneNumber &&
            (!IsCurrentUser(user) || await _authorizationService.AuthorizeAsync(_httpContextAccessor.HttpContext.User, UsersPermissions.EditOwnUser));
    }

    private bool IsCurrentUser(User user)
    {
        return _httpContextAccessor.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) == user.UserId;
    }
}
