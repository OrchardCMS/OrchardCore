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

[Admin, Feature("OrchardCore.OpenId.RemoteManagement.Cli")]
public sealed class RemoteManagementCliController : Controller
{
    private readonly IAuthorizationService _authorizationService;
    private readonly IRemoteManagementCliConfigurationService _cliConfiguration;
    private readonly IRemoteManagementTenantConfigurationService _tenantConfiguration;
    private readonly IShellHost _shellHost;
    private readonly ShellSettings _shellSettings;
    private readonly INotifier _notifier;
    private readonly IDisplayManager<RemoteManagementCliViewModel> _displayManager;
    private readonly IUpdateModelAccessor _updateModelAccessor;
    internal readonly IHtmlLocalizer H;

    public RemoteManagementCliController(IAuthorizationService authorizationService,
        IRemoteManagementCliConfigurationService cliConfiguration,
        IRemoteManagementTenantConfigurationService tenantConfiguration,
        IShellHost shellHost, ShellSettings shellSettings, INotifier notifier,
        IDisplayManager<RemoteManagementCliViewModel> displayManager, IUpdateModelAccessor updateModelAccessor,
        IHtmlLocalizer<RemoteManagementCliController> localizer)
    {
        _authorizationService = authorizationService;
        _cliConfiguration = cliConfiguration;
        _tenantConfiguration = tenantConfiguration;
        _shellHost = shellHost;
        _shellSettings = shellSettings;
        _notifier = notifier;
        _displayManager = displayManager;
        _updateModelAccessor = updateModelAccessor;
        H = localizer;
    }

    [Admin("RemoteManagement/Cli", "RemoteManagementCli")]
    public async Task<IActionResult> Index()
    {
        if (!await _authorizationService.AuthorizeAsync(User, RemoteManagementPermissions.ManageRemoteManagementConfiguration))
        {
            return Forbid();
        }

        var model = new RemoteManagementCliViewModel { IsConfigured = await _cliConfiguration.IsConfiguredAsync() };
        model.Editor = await _displayManager.BuildEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: false);

        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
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
            await _tenantConfiguration.ConfigureAsync();
        }
        catch (ValidationException exception)
        {
            await _notifier.ErrorAsync(H["Remote management could not be configured: {0}", exception.Message]);
            return RedirectToAction(nameof(Index));
        }

        await _cliConfiguration.ConfigureAsync();
        await _notifier.SuccessAsync(H["Pomi CLI authentication was configured successfully."]);
        await _shellHost.ReleaseShellContextAsync(_shellSettings);
        return RedirectToAction(nameof(Index));
    }
}
