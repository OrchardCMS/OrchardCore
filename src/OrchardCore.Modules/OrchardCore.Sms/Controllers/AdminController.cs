using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using OrchardCore.Admin;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Sms.ViewModels;

namespace OrchardCore.Sms.Controllers;

public sealed class AdminController : Controller
{
    private readonly IOptionsMonitor<SmsProviderOptions> _smsProviderOptions;
    private readonly IPhoneFormatValidator _phoneFormatValidator;
    private readonly INotifier _notifier;
    private readonly IAuthorizationService _authorizationService;
    private readonly ISmsProviderResolver _smsProviderResolver;
    private readonly IDisplayManager<SmsTestViewModel> _smsTestDisplayManager;
    private readonly IUpdateModelAccessor _updateModelAccessor;

    internal readonly IHtmlLocalizer H;
    internal readonly IStringLocalizer S;

    public AdminController(
        IOptionsMonitor<SmsProviderOptions> smsProviderOptions,
        IPhoneFormatValidator phoneFormatValidator,
        ISmsProviderResolver smsProviderResolver,
        INotifier notifier,
        IAuthorizationService authorizationService,
        IDisplayManager<SmsTestViewModel> smsTestDisplayManager,
        IUpdateModelAccessor updateModelAccessor,
        IHtmlLocalizer<AdminController> htmlLocalizer,
        IStringLocalizer<AdminController> stringLocalizer)
    {
        _smsProviderOptions = smsProviderOptions;
        _phoneFormatValidator = phoneFormatValidator;
        _smsProviderResolver = smsProviderResolver;
        _notifier = notifier;
        _authorizationService = authorizationService;
        _smsTestDisplayManager = smsTestDisplayManager;
        _updateModelAccessor = updateModelAccessor;
        H = htmlLocalizer;
        S = stringLocalizer;
    }

    [Admin("sms/test", "SmsProviderTest")]
    public async Task<IActionResult> Test()
    {
        if (!await _authorizationService.AuthorizeAsync(User, SmsPermissions.ManageSmsSettings))
        {
            return Forbid();
        }

        var model = new SmsTestViewModel();

        PopulateModel(model);

        model.Editor = await _smsTestDisplayManager.BuildEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: true);

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Test(SmsTestViewModel model)
    {
        if (!await _authorizationService.AuthorizeAsync(User, SmsPermissions.ManageSmsSettings))
        {
            return Forbid();
        }

        // The providers are listed by the editor, which is also rendered when the message can't be sent.
        PopulateModel(model);

        model.Editor = await _smsTestDisplayManager.UpdateEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: true);

        if (ModelState.IsValid)
        {
            var provider = await _smsProviderResolver.GetAsync(model.Provider);

            if (provider is null)
            {
                ModelState.AddModelError(nameof(model.Provider), S["Please select a valid provider."]);
            }
            else if (!_phoneFormatValidator.IsValid(model.PhoneNumber))
            {
                ModelState.AddModelError(nameof(model.PhoneNumber), S["Please provide a valid phone number."]);
            }
            else
            {
                var result = await provider.SendAsync(new SmsMessage()
                {
                    To = model.PhoneNumber,
                    Body = S["This is a test SMS message."],
                });

                if (result.Succeeded)
                {
                    await _notifier.SuccessAsync(H["The test SMS message has been successfully sent."]);

                    return RedirectToAction(nameof(Test));
                }
                else
                {
                    await _notifier.ErrorAsync(H["The test SMS message failed to send."]);
                }
            }
        }

        return View(model);
    }

    private void PopulateModel(SmsTestViewModel model)
    {
        model.Providers = _smsProviderOptions.CurrentValue.Providers
            .Where(entry => entry.Value.IsEnabled)
            .Select(entry => new SelectListItem(entry.Value.DisplayName ?? entry.Key, entry.Key))
            .OrderBy(item => item.Text)
            .ToArray();
    }
}
