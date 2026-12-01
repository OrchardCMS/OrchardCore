using Microsoft.AspNetCore.Authorization;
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

        IEnumerable<Integration> integrations = await _integrationManager.GetAllAsync();

        if (!string.IsNullOrWhiteSpace(options.Search))
        {
            integrations = integrations.Where(integration =>
                (integration.Name?.Contains(options.Search, StringComparison.OrdinalIgnoreCase) ?? false)
                || (providers.FirstOrDefault(provider => provider.Name == integration.ProviderName)?.DisplayName.Contains(options.Search, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        if (!string.IsNullOrEmpty(options.Type))
        {
            // An integration is of the type of its provider, the integrations of the configuration included.
            integrations = integrations.Where(integration =>
                string.Equals(
                    providers.FirstOrDefault(provider => provider.Name == integration.ProviderName)?.Type.Name,
                    options.Type,
                    StringComparison.OrdinalIgnoreCase));
        }

        var matches = integrations
            .OrderBy(integration => integration.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        // Maintain previous route data when generating page links.
        var routeData = new RouteData(GetFilterRouteValues(options));

        var providerGroups = providers
            .GroupBy(provider => provider.Type.Name, StringComparer.OrdinalIgnoreCase)
            .Select(group => new IntegrationProviderGroupViewModel
            {
                Type = group.First().Type,
                Providers = group.ToArray(),
            })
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
        };

        model.Options.BulkActions =
        [
            new SelectListItem(S["Enable"], nameof(IntegrationBulkAction.Enable)),
            new SelectListItem(S["Disable"], nameof(IntegrationBulkAction.Disable)),
            new SelectListItem(S["Delete"], nameof(IntegrationBulkAction.Remove)),
        ];

        // The AdminList shape renders the integrations with the configured layout (List, Grid, ...).
        // The type filter renders at the end of the toolbar, next to the bulk actions.
        model.List = new AdminListContext<Integration>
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

    [HttpPost]
    [ActionName(nameof(Index))]
    [FormValueRequired("submit.BulkAction")]
    [Admin("integrations", "IntegrationsIndex")]
    public async Task<ActionResult> IndexPost(IntegrationListOptions options, IEnumerable<string> itemIds)
    {
        if (!await _authorizationService.AuthorizeAsync(User, IntegrationPermissions.ManageIntegrations))
        {
            return Forbid();
        }

        if (options is null || itemIds?.Any() != true)
        {
            return RedirectToAction(nameof(Index));
        }

        var counter = 0;

        foreach (var id in itemIds)
        {
            var integration = await _integrationManager.FindByIdAsync(id);

            // The integrations defined in the configuration of the tenant can't be changed from the admin.
            if (integration is null || integration.IsReadOnly)
            {
                continue;
            }

            switch (options.BulkAction)
            {
                case IntegrationBulkAction.Enable when !integration.IsEnabled:
                case IntegrationBulkAction.Disable when integration.IsEnabled:
                    integration.IsEnabled = options.BulkAction == IntegrationBulkAction.Enable;
                    await _integrationManager.UpdateAsync(integration);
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

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Admin("integrations/add/{providerName}", "IntegrationsAdd")]
    public async Task<IActionResult> Add(string providerName)
    {
        if (!await _authorizationService.AuthorizeAsync(User, IntegrationPermissions.ManageIntegrations))
        {
            return Forbid();
        }

        var provider = await _providerManager.FindByNameAsync(providerName);

        if (provider is null)
        {
            await _notifier.ErrorAsync(H["Unable to find a provider named '{0}'.", providerName]);

            return RedirectToAction(nameof(Index));
        }

        if (!provider.IsEnabled)
        {
            // The tenant is reloaded at the end of the request, so the configuration screen of the provider is
            // available when the browser follows the redirection.
            await _providerManager.EnableAsync(provider);

            await _notifier.SuccessAsync(H["The '{0}' provider is now available. Configure the integration below.", provider.DisplayName]);
        }

        return RedirectToAction(nameof(Create), new { providerName });
    }

    [Admin("integrations/create/{providerName}", "IntegrationsCreate")]
    public async Task<IActionResult> Create(string providerName)
    {
        if (!await _authorizationService.AuthorizeAsync(User, IntegrationPermissions.ManageIntegrations))
        {
            return Forbid();
        }

        var provider = await GetEnabledProviderAsync(providerName);

        if (provider is null)
        {
            return RedirectToAction(nameof(Index));
        }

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
    public async Task<IActionResult> CreatePost(string providerName)
    {
        if (!await _authorizationService.AuthorizeAsync(User, IntegrationPermissions.ManageIntegrations))
        {
            return Forbid();
        }

        var provider = await GetEnabledProviderAsync(providerName);

        if (provider is null)
        {
            return RedirectToAction(nameof(Index));
        }

        var integration = await _integrationManager.NewAsync(provider.Name);

        var model = new IntegrationEditViewModel
        {
            DisplayName = provider.DisplayName,
            Provider = provider,
            Editor = await _displayManager.UpdateEditorAsync(integration, _updateModelAccessor.ModelUpdater, isNew: true),
        };

        if (ModelState.IsValid)
        {
            await ValidateAsync(integration);
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        await _integrationManager.CreateAsync(integration);

        await _notifier.SuccessAsync(H["The '{0}' integration has been created.", integration.Name]);

        return RedirectToAction(nameof(Index));
    }

    [Admin("integrations/edit/{id}", "IntegrationsEdit")]
    public async Task<IActionResult> Edit(string id)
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

        var model = new IntegrationEditViewModel
        {
            Id = integration.Id,
            DisplayName = integration.Name,
            IsReadOnly = integration.IsReadOnly,
            Provider = await _providerManager.FindByNameAsync(integration.ProviderName),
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

        var displayName = integration.Name;

        var model = new IntegrationEditViewModel
        {
            Id = integration.Id,
            DisplayName = displayName,
            Provider = await _providerManager.FindByNameAsync(integration.ProviderName),
            Editor = await _displayManager.UpdateEditorAsync(integration, _updateModelAccessor.ModelUpdater, isNew: false),
        };

        if (ModelState.IsValid)
        {
            await ValidateAsync(integration);
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        await _integrationManager.UpdateAsync(integration);

        await _notifier.SuccessAsync(H["The '{0}' integration has been updated.", integration.Name]);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Admin("integrations/delete/{id}", "IntegrationsDelete")]
    public async Task<IActionResult> Delete(string id)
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

            return RedirectToAction(nameof(Index));
        }

        if (await _integrationManager.DeleteAsync(integration))
        {
            await _notifier.SuccessAsync(H["The '{0}' integration has been deleted.", integration.Name]);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Admin("integrations/enable/{id}", "IntegrationsEnable")]
    public Task<IActionResult> Enable(string id)
        => ToggleAsync(id, isEnabled: true);

    [HttpPost]
    [Admin("integrations/disable/{id}", "IntegrationsDisable")]
    public Task<IActionResult> Disable(string id)
        => ToggleAsync(id, isEnabled: false);

    private async Task<IActionResult> ToggleAsync(string id, bool isEnabled)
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

            return RedirectToAction(nameof(Index));
        }

        if (integration.IsEnabled != isEnabled)
        {
            integration.IsEnabled = isEnabled;

            await _integrationManager.UpdateAsync(integration);
        }

        if (isEnabled)
        {
            await _notifier.SuccessAsync(H["The '{0}' integration has been enabled.", integration.Name]);
        }
        else
        {
            await _notifier.SuccessAsync(H["The '{0}' integration has been disabled.", integration.Name]);
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<IntegrationProvider> GetEnabledProviderAsync(string providerName)
    {
        var provider = await _providerManager.FindByNameAsync(providerName);

        if (provider is null)
        {
            await _notifier.ErrorAsync(H["Unable to find a provider named '{0}'.", providerName]);

            return null;
        }

        if (!provider.IsEnabled)
        {
            await _notifier.ErrorAsync(H["The '{0}' provider isn't enabled. Add an integration from the list to enable it.", provider.DisplayName]);

            return null;
        }

        return provider;
    }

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
                foreach (var memberName in error.MemberNames)
                {
                    ModelState.TryAddModelError(memberName, error.ErrorMessage);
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
