using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Mvc.ModelBinding;
using OrchardCore.Users.Models;
using OrchardCore.Users.ViewModels;

namespace OrchardCore.Users.Drivers;

public sealed class UserDisplayDriver : DisplayDriver<User>
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IAuthorizationService _authorizationService;

    internal readonly IStringLocalizer S;

    public UserDisplayDriver(
        IHttpContextAccessor httpContextAccessor,
        IAuthorizationService authorizationService,
        IStringLocalizer<UserDisplayDriver> stringLocalizer)
    {
        _httpContextAccessor = httpContextAccessor;
        _authorizationService = authorizationService;
        S = stringLocalizer;
    }

    public override Task<IDisplayResult> DisplayAsync(User user, BuildDisplayContext context)
    {
        return CombineAsync(
            Initialize<SummaryAdminUserViewModel>("UserCheckbox", model => model.User = user).Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Checkbox:1")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Select:1"),
            Initialize<SummaryAdminUserViewModel>("UserFields", model => model.User = user).Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Header:1")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "User:1"),
            Initialize<SummaryAdminUserViewModel>("UserInfo", model => model.User = user).Location(OrchardCoreConstants.DisplayType.DetailAdmin, "Content:5"),
            Initialize<SummaryAdminUserViewModel>("UserButtons", model => model.User = user).Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Actions:1")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Actions:1"),
            Initialize<SummaryAdminUserViewModel>("UserActionsMenu", model => model.User = user).Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "ActionsMenu:5")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "ActionsMenu:5")
        );
    }

    public override async Task<IDisplayResult> EditAsync(User user, BuildEditorContext context)
    {
        if (!await _authorizationService.AuthorizeAsync(_httpContextAccessor.HttpContext.User, UsersPermissions.EditUsers, user))
        {
            return null;
        }

        // The password is only set when the user is created.
        if (!context.IsNew)
        {
            return null;
        }

        return Initialize<EditUserViewModel>("UserFields_Edit", model =>
        {
            model.IsNewRequest = context.IsNew;
        })
        .Location(l => l.Zone("Content", "1.5").Card(UsersLocalizationSources.Password, "20"));
    }

    public override async Task<IDisplayResult> UpdateAsync(User user, UpdateEditorContext context)
    {
        // To prevent html injection when updating the user must meet all authorization requirements.
        if (!await _authorizationService.AuthorizeAsync(_httpContextAccessor.HttpContext.User, UsersPermissions.EditUsers, user))
        {
            // When the user is only editing their profile never update this part of the user.
            return await EditAsync(user, context);
        }

        var model = new EditUserViewModel();

        await context.Updater.TryUpdateModelAsync(model, Prefix);

        if (context.IsNew)
        {
            if (string.IsNullOrWhiteSpace(model.Password))
            {
                context.Updater.ModelState.AddModelError(Prefix, nameof(model.Password), S["A password is required."]);
            }

            if (model.Password != model.PasswordConfirmation)
            {
                context.Updater.ModelState.AddModelError(Prefix, nameof(model.Password), S["The password and the password confirmation fields must match."]);
            }
        }

        if (!context.Updater.ModelState.IsValid)
        {
            return await EditAsync(user, context);
        }

        return await EditAsync(user, context);
    }
}
