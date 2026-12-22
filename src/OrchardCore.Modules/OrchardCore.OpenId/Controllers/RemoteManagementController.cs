using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using OrchardCore.Admin;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Environment.Shell;
using OrchardCore.Modules;
using OrchardCore.OpenId.ViewModels;
using OrchardCore.RemoteManagement;

namespace OrchardCore.OpenId.Controllers;

[Admin, Feature("OrchardCore.OpenId.RemoteManagement")]
public sealed class RemoteManagementController : Controller
{
    private readonly IAuthorizationService _authorizationService;
    private readonly INotifier _notifier;
    private readonly RemoteManagementConfigurationService _configurationService;
    private readonly IShellHost _shellHost;
    private readonly ShellSettings _shellSettings;
    private readonly IShellFeaturesManager _shellFeaturesManager;
    private readonly IDisplayManager<RemoteManagementViewModel> _displayManager;
    private readonly IUpdateModelAccessor _updateModelAccessor;

    internal readonly IHtmlLocalizer H;

    public RemoteManagementController(
        IAuthorizationService authorizationService,
        INotifier notifier,
        RemoteManagementConfigurationService configurationService,
        IShellHost shellHost,
        ShellSettings shellSettings,
        IShellFeaturesManager shellFeaturesManager,
        IDisplayManager<RemoteManagementViewModel> displayManager,
        IUpdateModelAccessor updateModelAccessor,
        IHtmlLocalizer<RemoteManagementController> htmlLocalizer)
    {
        _authorizationService = authorizationService;
        _notifier = notifier;
        _configurationService = configurationService;
        _shellHost = shellHost;
        _shellSettings = shellSettings;
        _shellFeaturesManager = shellFeaturesManager;
        _displayManager = displayManager;
        _updateModelAccessor = updateModelAccessor;
        H = htmlLocalizer;
    }

    [Admin("RemoteManagement", "RemoteManagement")]
    public async Task<IActionResult> Index()
    {
        if (!await _authorizationService.AuthorizeAsync(User, RemoteManagementPermissions.ManageRemoteManagementConfiguration))
        {
            return Forbid();
        }

        var model = new RemoteManagementViewModel
        {
            Status = await _configurationService.GetStatusAsync(),
            IsCliEnabled = await _shellFeaturesManager.IsFeatureEnabledAsync("OrchardCore.OpenId.RemoteManagement.Cli"),
            IsMcpEnabled = await _shellFeaturesManager.IsFeatureEnabledAsync("OrchardCore.OpenId.RemoteManagement.Mcp"),
        };

        model.Editor = await _displayManager.BuildEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: false);

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Configure()
    {
        // Configuring rewrites the OpenID server settings, which managing remote management doesn't imply.
        if (!await _authorizationService.AuthorizeAsync(User, RemoteManagementPermissions.ManageRemoteManagementConfiguration) ||
            !await _authorizationService.AuthorizeAsync(User, OpenIdPermissions.ManageServerSettings))
        {
            return Forbid();
        }

        try
        {
            await _configurationService.ConfigureAsync();
        }
        catch (ValidationException exception)
        {
            await _notifier.ErrorAsync(H["Remote management could not be configured: {0}", exception.Message]);
            return RedirectToAction(nameof(Index));
        }

        await _notifier.SuccessAsync(H["Remote management authentication was configured successfully."]);
        await _shellHost.ReleaseShellContextAsync(_shellSettings);

        return RedirectToAction(nameof(Index));
    }
}
