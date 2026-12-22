using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using OrchardCore.Admin;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.DisplayManagement.Shapes;
using OrchardCore.Integrations.Models;
using OrchardCore.Integrations.ViewModels;
using OrchardCore.Navigation;
using OrchardCore.Routing;

namespace OrchardCore.Integrations.Controllers;

public sealed class AdminController : Controller
{
    private const string OptionsSearch = "Options.Search";
    private const string OptionsType = "Options.Type";
    private const string PendingCredentialsPurpose = "OrchardCore.Integrations.PendingCredentials";

    private readonly IAuthorizationService _authorizationService;
    private readonly IIntegrationManager _integrationManager;
    private readonly IIntegrationProviderManager _providerManager;
    private readonly IDisplayManager<Integration> _displayManager;
    private readonly IUpdateModelAccessor _updateModelAccessor;
    private readonly INotifier _notifier;

    internal readonly IHtmlLocalizer H;
    internal readonly IStringLocalizer S;

    public AdminController(
        IAuthorizationService authorizationService,
        IIntegrationManager integrationManager,
        IIntegrationProviderManager providerManager,
        IDisplayManager<Integration> displayManager,
        IUpdateModelAccessor updateModelAccessor,
        INotifier notifier,
        IHtmlLocalizer<AdminController> htmlLocalizer,
        IStringLocalizer<AdminController> stringLocalizer)
    {
        _authorizationService = authorizationService;
        _integrationManager = integrationManager;
        _providerManager = providerManager;
        _displayManager = displayManager;
        _updateModelAccessor = updateModelAccessor;
        _notifier = notifier;
        H = htmlLocalizer;
        S = stringLocalizer;
    }

    [Admin("integrations", "IntegrationsIndex")]
    public async Task<IActionResult> Index(
        IntegrationListOptions options,
        PagerParameters pagerParameters,
        [FromServices] IOptions<PagerOptions> pagerOptions,
        [FromServices] IShapeFactory shapeFactory)
    {
        if (!await _authorizationService.AuthorizeAsync(User, IntegrationPermissions.ManageIntegrations))
        {
            return Forbid();
        }

        options ??= new IntegrationListOptions();

        var pager = new Pager(pagerParameters, pagerOptions.Value);
        var providers = await _providerManager.GetProvidersAsync();
        var integrations = await _integrationManager.GetAllAsync();

        // The page lists one row per provider that has integrations, the integrations of the configuration included.
        IEnumerable<IntegrationProviderEntry> entries = integrations
            .GroupBy(integration => integration.ProviderName, StringComparer.Ordinal)
            .Select(group => new IntegrationProviderEntry
            {
                ProviderName = group.Key,
                Provider = providers.FirstOrDefault(provider => provider.Name == group.Key),
                Integrations = group
                    .OrderBy(integration => integration.Name, StringComparer.OrdinalIgnoreCase)
                    .ToArray(),
            });

        if (!string.IsNullOrWhiteSpace(options.Search))
        {
            entries = entries.Where(entry =>
                entry.DisplayName.Contains(options.Search, StringComparison.OrdinalIgnoreCase)
                || entry.Integrations.Any(integration => integration.Name?.Contains(options.Search, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        if (!string.IsNullOrEmpty(options.Type))
        {
            entries = entries.Where(entry => entry.Provider?.HasType(options.Type) == true);
        }

        // The providers are sorted like in the dialog configuring them, and the unavailable ones come last.
        var positions = providers
            .Select((provider, index) => (provider.Name, Index: index))
            .ToDictionary(entry => entry.Name, entry => entry.Index, StringComparer.Ordinal);

        var matches = entries
            .OrderBy(entry => positions.TryGetValue(entry.ProviderName, out var position) ? position : int.MaxValue)
            .ThenBy(entry => entry.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        // Maintain previous route data when generating page links.
        var routeData = new RouteData(GetFilterRouteValues(options));

        // A provider offering several types of integrations is listed under each of them.
        var providerGroups = providers
            .SelectMany(provider => provider.Types.Select(type => (Type: type, Provider: provider)))
            .GroupBy(entry => entry.Type.Name, StringComparer.OrdinalIgnoreCase)
            .Select(group => new IntegrationProviderGroupViewModel
            {
                Type = group.First().Type,
                Providers = group
                    .Select(entry => entry.Provider)
                    .OrderBy(provider => provider.DisplayName, StringComparer.OrdinalIgnoreCase)
                    .ToArray(),
            })
            .OrderBy(group => group.Type.Position)
            .ThenBy(group => group.Type.DisplayName?.Value ?? group.Type.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        options.Types =
        [
            new SelectListItem(S["All types"], string.Empty),
            .. providerGroups.Select(group => new SelectListItem(
                group.Type.DisplayName?.Value ?? group.Type.Name,
                group.Type.Name,
                string.Equals(group.Type.Name, options.Type, StringComparison.OrdinalIgnoreCase))),
        ];

        var model = new IntegrationsIndexViewModel
        {
            Models = matches.Skip(pager.GetStartIndex()).Take(pager.PageSize).ToList(),
            Options = options,
            Pager = await shapeFactory.PagerAsync(pager, matches.Count, routeData),
            ProviderGroups = providerGroups,
            IntegrationCounts = integrations
                .GroupBy(integration => integration.ProviderName, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal),
        };

        // The AdminList shape renders the providers with the configured layout (List, Grid, ...).
        // The type filter renders at the end of the toolbar.
        model.List = new AdminListContext<IntegrationProviderEntry>
        {
            Source = model.Models,
            Pager = model.Pager,
            ToolbarActions = await shapeFactory.CreateAsync("IntegrationsFilters", Arguments.From(new
            {
                Options = options,
            })),
        };

        return View(model);
    }

    [HttpPost]
    [ActionName(nameof(Index))]
    [FormValueRequired("submit.Filter")]
    [Admin("integrations", "IntegrationsIndex")]
    public ActionResult IndexFilterPost(IntegrationsIndexViewModel model)
        => RedirectToAction(nameof(Index), GetFilterRouteValues(model.Options ?? new IntegrationListOptions()));

    /// <summary>
    /// Opens the screen configuring a provider: the editor of its integration, new or existing, when it has a single
    /// one, or the list of its integrations when it can have several ones. Nothing is enabled until an integration is
    /// saved.
    /// </summary>
    [Admin("integrations/configure/{providerName}", "IntegrationsConfigure")]
    public async Task<IActionResult> Configure(string providerName)
    {
        if (!await _authorizationService.AuthorizeAsync(User, IntegrationPermissions.ManageIntegrations))
        {
            return Forbid();
        }

        var provider = await GetProviderAsync(providerName);

        if (provider is null)
        {
            return RedirectToAction(nameof(Index));
        }

        var integrations = (await _integrationManager.GetByProviderAsync(provider.Name)).ToArray();

        // A provider that only allowed one integration more recently may still have several ones.
        if (provider.AllowMultipleInstances || integrations.Length > 1)
        {
            return RedirectToAction(nameof(Instances), new { providerName = provider.Name });
        }

        if (integrations.Length == 1)
        {
            return RedirectToAction(nameof(Edit), new { id = integrations[0].Id });
        }

        return RedirectToAction(nameof(Create), new { providerName = provider.Name });
    }

    [Admin("integrations/provider/{providerName}", "IntegrationsInstances")]
    public async Task<IActionResult> Instances(
        string providerName,
        IntegrationListOptions options,
        PagerParameters pagerParameters,
        [FromServices] IOptions<PagerOptions> pagerOptions,
        [FromServices] IShapeFactory shapeFactory)
    {
        if (!await _authorizationService.AuthorizeAsync(User, IntegrationPermissions.ManageIntegrations))
        {
            return Forbid();
        }

        var provider = await GetProviderAsync(providerName);

        if (provider is null)
        {
            return RedirectToAction(nameof(Index));
        }

        options ??= new IntegrationListOptions();

        var pager = new Pager(pagerParameters, pagerOptions.Value);

        IEnumerable<Integration> integrations = await _integrationManager.GetByProviderAsync(provider.Name);

        if (!string.IsNullOrWhiteSpace(options.Search))
        {
            integrations = integrations.Where(integration => integration.Name?.Contains(options.Search, StringComparison.OrdinalIgnoreCase) ?? false);
        }

        var matches = integrations
            .OrderBy(integration => integration.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        // Maintain previous route data when generating page links.
        var routeData = new RouteData(GetFilterRouteValues(options));
        routeData.Values[nameof(providerName)] = provider.Name;

        var model = new IntegrationInstancesViewModel
        {
            Provider = provider,
            Models = matches.Skip(pager.GetStartIndex()).Take(pager.PageSize).ToList(),
            Options = options,
            Pager = await shapeFactory.PagerAsync(pager, matches.Count, routeData),
        };

        model.Options.BulkActions =
        [
            new SelectListItem(S["Enable"], nameof(IntegrationBulkAction.Enable)),
            new SelectListItem(S["Disable"], nameof(IntegrationBulkAction.Disable)),
            new SelectListItem(S["Delete"], nameof(IntegrationBulkAction.Remove)),
        ];

        // The AdminList shape renders the integrations with the configured layout (List, Grid, ...).
        model.List = new AdminListContext<Integration>
        {
            Source = model.Models,
            Pager = model.Pager,
        };

        return View(model);
    }

    [HttpPost]
    [ActionName(nameof(Instances))]
    [FormValueRequired("submit.Filter")]
    [Admin("integrations/provider/{providerName}", "IntegrationsInstances")]
    public ActionResult InstancesFilterPost(string providerName, IntegrationInstancesViewModel model)
    {
        var routeValues = GetFilterRouteValues(model.Options ?? new IntegrationListOptions());
        routeValues[nameof(providerName)] = providerName;

        return RedirectToAction(nameof(Instances), routeValues);
    }

    [HttpPost]
    [ActionName(nameof(Instances))]
    [FormValueRequired("submit.BulkAction")]
    [Admin("integrations/provider/{providerName}", "IntegrationsInstances")]
    public async Task<ActionResult> InstancesPost(string providerName, IntegrationListOptions options, IEnumerable<string> itemIds)
    {
        if (!await _authorizationService.AuthorizeAsync(User, IntegrationPermissions.ManageIntegrations))
        {
            return Forbid();
        }

        if (options is null || itemIds?.Any() != true)
        {
            return RedirectToAction(nameof(Instances), new { providerName });
        }

        var counter = 0;
        var enabledAny = false;

        foreach (var id in itemIds)
        {
            var integration = await _integrationManager.FindByIdAsync(id);

            // The integrations defined in the configuration of the tenant can't be changed from the admin.
            if (integration is null || integration.IsReadOnly || !string.Equals(integration.ProviderName, providerName, StringComparison.Ordinal))
            {
                continue;
            }

            switch (options.BulkAction)
            {
                case IntegrationBulkAction.Enable when !integration.IsEnabled:
                case IntegrationBulkAction.Disable when integration.IsEnabled:
                    integration.IsEnabled = options.BulkAction == IntegrationBulkAction.Enable;
                    await _integrationManager.UpdateAsync(integration);
                    enabledAny |= integration.IsEnabled;
                    counter++;
                    break;

                case IntegrationBulkAction.Remove:
                    if (await _integrationManager.DeleteAsync(integration))
                    {
                        counter++;
                    }
                    break;
            }
        }

        if (enabledAny)
        {
            await EnableProviderAsync(await _providerManager.FindByNameAsync(providerName));
        }

        switch (options.BulkAction)
        {
            case IntegrationBulkAction.Enable:
                await _notifier.SuccessAsync(H.Plural(counter, "1 integration has been enabled.", "{0} integrations have been enabled."));
                break;
            case IntegrationBulkAction.Disable:
                await _notifier.SuccessAsync(H.Plural(counter, "1 integration has been disabled.", "{0} integrations have been disabled."));
                break;
            case IntegrationBulkAction.Remove:
                await _notifier.SuccessAsync(H.Plural(counter, "1 integration has been deleted.", "{0} integrations have been deleted."));
                break;
            case IntegrationBulkAction.None:
                break;
            default:
                return BadRequest();
        }

        return RedirectToAction(nameof(Instances), new { providerName });
    }

    [Admin("integrations/create/{providerName}", "IntegrationsCreate")]
    public async Task<IActionResult> Create(string providerName)
    {
        if (!await _authorizationService.AuthorizeAsync(User, IntegrationPermissions.ManageIntegrations))
        {
            return Forbid();
        }

        var provider = await GetProviderAsync(providerName);

        if (provider is null)
        {
            return RedirectToAction(nameof(Index));
        }

        // A provider that can only have one integration is configured from the editor of the one it has.
        if (!provider.AllowMultipleInstances)
        {
            var existing = (await _integrationManager.GetByProviderAsync(provider.Name)).FirstOrDefault();

            if (existing is not null)
            {
                return RedirectToAction(nameof(Edit), new { id = existing.Id });
            }
        }

        // The editor is rendered by the feature of the provider enabled with the type of integrations, so nothing is
        // enabled until the integration is saved.
        var integration = await _integrationManager.NewAsync(provider.Name);

        integration.Name = await GetUniqueNameAsync(provider.DisplayName);

        var model = new IntegrationEditViewModel
        {
            DisplayName = provider.DisplayName,
            Provider = provider,
            Editor = await _displayManager.BuildEditorAsync(integration, _updateModelAccessor.ModelUpdater, isNew: true),
        };

        return View(model);
    }

    [HttpPost]
    [ActionName(nameof(Create))]
    [Admin("integrations/create/{providerName}", "IntegrationsCreate")]
    public async Task<IActionResult> CreatePost(
        string providerName,
        string pendingCredentials,
        [FromServices] IDataProtectionProvider dataProtectionProvider,
        [FromServices] IOptions<IntegrationCredentialOptions> credentialOptions)
    {
        if (!await _authorizationService.AuthorizeAsync(User, IntegrationPermissions.ManageIntegrations))
        {
            return Forbid();
        }

        var provider = await GetProviderAsync(providerName);

        if (provider is null)
        {
            return RedirectToAction(nameof(Index));
        }

        var integration = await _integrationManager.NewAsync(provider.Name);

        // The credentials entered before a validation error are kept, as their editors say they are stored.
        var credentials = credentialOptions.Value.Credentials
            .Where(credential => string.Equals(credential.ProviderName, provider.Name, StringComparison.Ordinal))
            .ToArray();

        var pendingProtector = dataProtectionProvider.CreateProtector(PendingCredentialsPurpose).ToTimeLimitedDataProtector();

        RestorePendingCredentials(integration, credentials, pendingProtector, pendingCredentials);

        var model = new IntegrationEditViewModel
        {
            DisplayName = provider.DisplayName,
            Provider = provider,
            Editor = await _displayManager.UpdateEditorAsync(integration, _updateModelAccessor.ModelUpdater, isNew: true),
        };

        await ValidateAsync(integration);

        if (!ModelState.IsValid)
        {
            model.PendingCredentials = ProtectPendingCredentials(integration, credentials, pendingProtector);

            return View(model);
        }

        await _integrationManager.CreateAsync(integration);

        // The provider is only enabled once it has an integration, which reloads the tenant at the end of the request.
        await EnableProviderAsync(provider);

        await _notifier.SuccessAsync(H["The '{0}' integration has been saved.", integration.Name]);

        return RedirectToProvider(provider);
    }

    [Admin("integrations/edit/{id}", "IntegrationsEdit")]
    public async Task<IActionResult> Edit(string id, [FromServices] IEnumerable<IDefaultIntegrationStore> defaultStores)
    {
        if (!await _authorizationService.AuthorizeAsync(User, IntegrationPermissions.ManageIntegrations))
        {
            return Forbid();
        }

        var integration = await _integrationManager.FindByIdAsync(id);

        if (integration is null)
        {
            return NotFound();
        }

        var provider = await _providerManager.FindByNameAsync(integration.ProviderName);
        var isDefault = false;

        foreach (var defaultStore in GetDefaultStores(provider, defaultStores))
        {
            isDefault |= string.Equals(await defaultStore.GetDefaultIdAsync(), integration.Id, StringComparison.Ordinal);
        }

        var model = new IntegrationEditViewModel
        {
            Id = integration.Id,
            DisplayName = integration.Name,
            IsReadOnly = integration.IsReadOnly,
            IsDefault = isDefault,
            Provider = provider,
            HasInstances = await HasInstancesAsync(provider, integration.ProviderName),
            Editor = await _displayManager.BuildEditorAsync(integration, _updateModelAccessor.ModelUpdater, isNew: false),
        };

        return View(model);
    }

    [HttpPost]
    [ActionName(nameof(Edit))]
    [Admin("integrations/edit/{id}", "IntegrationsEdit")]
    public async Task<IActionResult> EditPost(string id)
    {
        if (!await _authorizationService.AuthorizeAsync(User, IntegrationPermissions.ManageIntegrations))
        {
            return Forbid();
        }

        var integration = await _integrationManager.FindByIdAsync(id);

        if (integration is null)
        {
            return NotFound();
        }

        if (integration.IsReadOnly)
        {
            await _notifier.ErrorAsync(H["The '{0}' integration is defined in the configuration of the tenant and can't be changed here.", integration.Name]);

            return RedirectToAction(nameof(Edit), new { id });
        }

        var provider = await _providerManager.FindByNameAsync(integration.ProviderName);

        var model = new IntegrationEditViewModel
        {
            Id = integration.Id,
            DisplayName = integration.Name,
            Provider = provider,
            HasInstances = await HasInstancesAsync(provider, integration.ProviderName),
            Editor = await _displayManager.UpdateEditorAsync(integration, _updateModelAccessor.ModelUpdater, isNew: false),
        };

        await ValidateAsync(integration);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        await _integrationManager.UpdateAsync(integration);

        await EnableProviderAsync(provider);

        await _notifier.SuccessAsync(H["The '{0}' integration has been saved.", integration.Name]);

        return model.HasInstances
            ? RedirectToAction(nameof(Instances), new { providerName = integration.ProviderName })
            : RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Admin("integrations/delete/{id}", "IntegrationsDelete")]
    public async Task<IActionResult> Delete(string id, string returnUrl)
    {
        if (!await _authorizationService.AuthorizeAsync(User, IntegrationPermissions.ManageIntegrations))
        {
            return Forbid();
        }

        var integration = await _integrationManager.FindByIdAsync(id);

        if (integration is null)
        {
            return NotFound();
        }

        if (integration.IsReadOnly)
        {
            await _notifier.ErrorAsync(H["The '{0}' integration is defined in the configuration of the tenant and can't be deleted here.", integration.Name]);

            return RedirectToReturnUrl(returnUrl);
        }

        if (await _integrationManager.DeleteAsync(integration))
        {
            await _notifier.SuccessAsync(H["The '{0}' integration has been deleted.", integration.Name]);
        }

        return RedirectToReturnUrl(returnUrl);
    }

    [HttpPost]
    [Admin("integrations/default/{id}", "IntegrationsSetDefault")]
    public async Task<IActionResult> SetDefault(string id, string type, string returnUrl, [FromServices] IEnumerable<IDefaultIntegrationStore> defaultStores)
    {
        if (!await _authorizationService.AuthorizeAsync(User, IntegrationPermissions.ManageIntegrations))
        {
            return Forbid();
        }

        var integration = await _integrationManager.FindByIdAsync(id);

        if (integration is null)
        {
            return NotFound();
        }

        var provider = await _providerManager.FindByNameAsync(integration.ProviderName);
        var stores = GetDefaultStores(provider, defaultStores);

        // The type can be omitted when the provider only has one type with a default integration.
        var defaultStore = string.IsNullOrEmpty(type)
            ? (stores.Length == 1 ? stores[0] : null)
            : stores.FirstOrDefault(store => string.Equals(store.IntegrationType, type, StringComparison.OrdinalIgnoreCase));

        if (defaultStore is null || !integration.IsEnabled || !provider.IsEnabled)
        {
            await _notifier.ErrorAsync(H["The '{0}' integration can't be the default one: only an enabled integration whose provider is available can.", integration.Name]);

            return RedirectToReturnUrl(returnUrl);
        }

        await defaultStore.SetDefaultIdAsync(integration.Id);

        var integrationType = provider.Types.First(entry => string.Equals(entry.Name, defaultStore.IntegrationType, StringComparison.OrdinalIgnoreCase));

        await _notifier.SuccessAsync(H["The '{0}' integration is the default one of the '{1}' type.", integration.Name, integrationType.DisplayName?.Value ?? integrationType.Name]);

        return RedirectToReturnUrl(returnUrl);
    }

    [HttpPost]
    [Admin("integrations/enable/{id}", "IntegrationsEnable")]
    public Task<IActionResult> Enable(string id, string returnUrl)
        => ToggleAsync(id, isEnabled: true, returnUrl);

    [HttpPost]
    [Admin("integrations/disable/{id}", "IntegrationsDisable")]
    public Task<IActionResult> Disable(string id, string returnUrl)
        => ToggleAsync(id, isEnabled: false, returnUrl);

    private async Task<IActionResult> ToggleAsync(string id, bool isEnabled, string returnUrl)
    {
        if (!await _authorizationService.AuthorizeAsync(User, IntegrationPermissions.ManageIntegrations))
        {
            return Forbid();
        }

        var integration = await _integrationManager.FindByIdAsync(id);

        if (integration is null)
        {
            return NotFound();
        }

        if (integration.IsReadOnly)
        {
            await _notifier.ErrorAsync(H["The '{0}' integration is defined in the configuration of the tenant and can't be changed here.", integration.Name]);

            return RedirectToReturnUrl(returnUrl);
        }

        if (integration.IsEnabled != isEnabled)
        {
            integration.IsEnabled = isEnabled;

            await _integrationManager.UpdateAsync(integration);
        }

        if (isEnabled)
        {
            await EnableProviderAsync(await _providerManager.FindByNameAsync(integration.ProviderName));

            await _notifier.SuccessAsync(H["The '{0}' integration has been enabled.", integration.Name]);
        }
        else
        {
            await _notifier.SuccessAsync(H["The '{0}' integration has been disabled.", integration.Name]);
        }

        return RedirectToReturnUrl(returnUrl);
    }

    private async Task<IntegrationProvider> GetProviderAsync(string providerName)
    {
        var provider = await _providerManager.FindByNameAsync(providerName);

        if (provider is null)
        {
            await _notifier.ErrorAsync(H["Unable to find a provider named '{0}'.", providerName]);
        }

        return provider;
    }

    // The provider is enabled the first time one of its integrations is saved, and the tenant is reloaded at the end
    // of the request.
    private async Task EnableProviderAsync(IntegrationProvider provider)
    {
        if (provider is not null && !provider.IsEnabled)
        {
            await _providerManager.EnableAsync(provider);
        }
    }

    private async Task<bool> HasInstancesAsync(IntegrationProvider provider, string providerName)
        => provider?.AllowMultipleInstances == true
            || (await _integrationManager.GetByProviderAsync(providerName)).Skip(1).Any();

    private RedirectToActionResult RedirectToProvider(IntegrationProvider provider)
        => provider.AllowMultipleInstances
            ? RedirectToAction(nameof(Instances), new { providerName = provider.Name })
            : RedirectToAction(nameof(Index));

    private IActionResult RedirectToReturnUrl(string returnUrl)
        => Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Index));

    private async Task ValidateAsync(Integration integration)
    {
        var result = await _integrationManager.ValidateAsync(integration);

        if (result.Succeeded)
        {
            return;
        }

        foreach (var error in result.Errors)
        {
            if (error.MemberNames.Any())
            {
                // The properties every integration has are edited under the prefix of the integration editor.
                foreach (var memberName in error.MemberNames)
                {
                    var key = $"{nameof(Integration)}.{memberName}";

                    // An editor may already have rejected the value, e.g. an empty name.
                    if (ModelState.TryGetValue(key, out var entry) && entry.Errors.Count > 0)
                    {
                        continue;
                    }

                    ModelState.TryAddModelError(key, error.ErrorMessage);
                }
            }
            else
            {
                ModelState.TryAddModelError(string.Empty, error.ErrorMessage);
            }
        }
    }

    private async Task<string> GetUniqueNameAsync(string name)
    {
        var integrations = await _integrationManager.GetAllAsync();
        var names = integrations.Select(integration => integration.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (!names.Contains(name))
        {
            return name;
        }

        for (var i = 2; ; i++)
        {
            var candidate = $"{name} {i}";

            if (!names.Contains(candidate))
            {
                return candidate;
            }
        }
    }

    private static IDefaultIntegrationStore[] GetDefaultStores(IntegrationProvider provider, IEnumerable<IDefaultIntegrationStore> defaultStores)
        => provider is null
            ? []
            : defaultStores.Where(store => provider.HasType(store.IntegrationType)).ToArray();

    private static void RestorePendingCredentials(
        Integration integration,
        IntegrationCredential[] credentials,
        ITimeLimitedDataProtector protector,
        string pendingCredentials)
    {
        if (string.IsNullOrEmpty(pendingCredentials) || credentials.Length == 0)
        {
            return;
        }

        JsonObject values;

        try
        {
            values = JsonNode.Parse(protector.Unprotect(pendingCredentials)) as JsonObject;
        }
        catch (CryptographicException)
        {
            return;
        }

        if (values is null)
        {
            return;
        }

        integration.Properties ??= [];

        foreach (var credential in credentials)
        {
            if (values[GetPendingCredentialKey(credential)] is not JsonValue value
                || !value.TryGetValue<string>(out var protectedValue)
                || string.IsNullOrEmpty(protectedValue))
            {
                continue;
            }

            if (integration.Properties[credential.SettingsName] is not JsonObject settings)
            {
                integration.Properties[credential.SettingsName] = settings = [];
            }

            settings[credential.ValueProperty] = protectedValue;
        }
    }

    private static string ProtectPendingCredentials(
        Integration integration,
        IntegrationCredential[] credentials,
        ITimeLimitedDataProtector protector)
    {
        var values = new JsonObject();

        foreach (var credential in credentials)
        {
            if (integration.Properties?[credential.SettingsName] is JsonObject settings
                && settings[credential.ValueProperty] is JsonValue value
                && value.TryGetValue<string>(out var protectedValue)
                && !string.IsNullOrEmpty(protectedValue))
            {
                values[GetPendingCredentialKey(credential)] = protectedValue;
            }
        }

        // The values are already protected by their providers, and are only kept for the time it takes to fix the form.
        return values.Count == 0 ? null : protector.Protect(values.ToJsonString(), TimeSpan.FromHours(1));
    }

    private static string GetPendingCredentialKey(IntegrationCredential credential)
        => $"{credential.SettingsName}.{credential.ValueProperty}";

    private static RouteValueDictionary GetFilterRouteValues(IntegrationListOptions options)
    {
        var values = new RouteValueDictionary();

        if (!string.IsNullOrEmpty(options.Search))
        {
            values[OptionsSearch] = options.Search;
        }

        if (!string.IsNullOrEmpty(options.Type))
        {
            values[OptionsType] = options.Type;
        }

        return values;
    }
}
