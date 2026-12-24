using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.Admin;
using OrchardCore.Data;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Shapes;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Removing;
using OrchardCore.Localization;
using OrchardCore.Modules;
using OrchardCore.Mvc.ModelBinding;
using OrchardCore.Navigation;
using OrchardCore.Recipes.Services;
using OrchardCore.Routing;
using OrchardCore.Tenants.Services;
using OrchardCore.Tenants.ViewModels;

namespace OrchardCore.Tenants.Controllers;

[Admin("Tenants/{action}/{id?}", "Tenants{action}")]
public sealed class AdminController : Controller
{
    private readonly IStringLocalizerFactory _localizerFactory;

    public const string CreateAndSetupValue = "createAndSetup";

    private readonly IShellHost _shellHost;
    private readonly IShellSettingsManager _shellSettingsManager;
    private readonly IShellRemovalManager _shellRemovalManager;
    private readonly IAuthorizationService _authorizationService;
    private readonly ShellSettings _currentShellSettings;
    private readonly IFeatureProfilesService _featureProfilesService;
    private readonly IEnumerable<IRecipeHarvester> _recipeHarvesters;
    private readonly IDataProtectionProvider _dataProtectorProvider;
    private readonly IClock _clock;
    private readonly INotifier _notifier;
    private readonly ITenantValidator _tenantValidator;
    private readonly PagerOptions _pagerOptions;
    private readonly TenantsOptions _tenantsOptions;
    private readonly TenantDatabasePatternResolver _tenantDatabasePatternResolver;
    private readonly Dictionary<string, DatabaseProvider> _databaseProviderLookup;
    private readonly ILogger _logger;
    private readonly IShapeFactory _shapeFactory;
    private readonly IDisplayManager<EditTenantViewModel> _tenantDisplayManager;
    private readonly IUpdateModelAccessor _updateModelAccessor;

    internal readonly IStringLocalizer S;
    internal readonly IHtmlLocalizer H;

    public AdminController(
        IShellHost shellHost,
        IShellSettingsManager shellSettingsManager,
        IShellRemovalManager shellRemovalManager,
        IAuthorizationService authorizationService,
        ShellSettings currentShellSettings,
        IFeatureProfilesService featureProfilesService,
        IEnumerable<IRecipeHarvester> recipeHarvesters,
        IDataProtectionProvider dataProtectorProvider,
        IClock clock,
        INotifier notifier,
        ITenantValidator tenantValidator,
        IEnumerable<DatabaseProvider> databaseProviders,
        IOptionsMonitor<PagerOptions> pagerOptions,
        IOptions<TenantsOptions> tenantsOptions,
        TenantDatabasePatternResolver tenantDatabasePatternResolver,
        ILogger<AdminController> logger,
        IShapeFactory shapeFactory,
        IDisplayManager<EditTenantViewModel> tenantDisplayManager,
        IUpdateModelAccessor updateModelAccessor,
        IStringLocalizer<AdminController> stringLocalizer,
        IHtmlLocalizer<AdminController> htmlLocalizer,
        IStringLocalizerFactory localizerFactory)
    {
        _localizerFactory = localizerFactory;
        _shellHost = shellHost;
        _shellSettingsManager = shellSettingsManager;
        _shellRemovalManager = shellRemovalManager;
        _authorizationService = authorizationService;
        _currentShellSettings = currentShellSettings;
        _featureProfilesService = featureProfilesService;
        _recipeHarvesters = recipeHarvesters;
        _dataProtectorProvider = dataProtectorProvider;
        _clock = clock;
        _notifier = notifier;
        _tenantValidator = tenantValidator;
        _pagerOptions = pagerOptions.CurrentValue;
        _tenantsOptions = tenantsOptions.Value;
        _tenantDatabasePatternResolver = tenantDatabasePatternResolver;
        _databaseProviderLookup = databaseProviders.ToDictionary(provider => provider.Value, StringComparer.OrdinalIgnoreCase);
        _logger = logger;
        _shapeFactory = shapeFactory;
        _tenantDisplayManager = tenantDisplayManager;
        _updateModelAccessor = updateModelAccessor;
        S = stringLocalizer;
        H = htmlLocalizer;
    }

    [Admin("Tenants", "Tenants")]
    public async Task<IActionResult> Index(
        TenantIndexOptions options,
        PagerParameters pagerParameters)
    {
        if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageTenants))
        {
            return Forbid();
        }

        if (!_currentShellSettings.IsDefaultShell())
        {
            return Forbid();
        }

        var allSettings = _shellHost.GetAllSettings();
        var dataProtector = _dataProtectorProvider.CreateProtector("Tokens").ToTimeLimitedDataProtector();

        var pager = new Pager(pagerParameters, _pagerOptions);

        var filteredSettings = allSettings;

        if (!string.IsNullOrWhiteSpace(options.Search))
        {
            filteredSettings = filteredSettings.Where(settings =>
                settings.Name.IndexOf(options.Search, StringComparison.OrdinalIgnoreCase) > -1 ||
                (settings.RequestUrlHost != null && settings.RequestUrlHost.IndexOf(options.Search, StringComparison.OrdinalIgnoreCase) > -1) ||
                (settings.RequestUrlPrefix != null && settings.RequestUrlPrefix.IndexOf(options.Search, StringComparison.OrdinalIgnoreCase) > -1));
        }

        if (!string.IsNullOrWhiteSpace(options.Category))
        {
            filteredSettings = filteredSettings.Where(settings => settings["Category"]?.Equals(options.Category, StringComparison.OrdinalIgnoreCase) == true);
        }

        filteredSettings = options.Status switch
        {
            TenantsState.Disabled => filteredSettings.Where(settings => settings.IsDisabled()),
            TenantsState.Running => filteredSettings.Where(settings => settings.IsRunning()),
            TenantsState.Uninitialized => filteredSettings.Where(settings => settings.IsUninitialized()),
            _ => filteredSettings,
        };

        var sortedSettings = (options.OrderBy switch
        {
            TenantsOrder.Name => filteredSettings.OrderBy(settings => settings.Name),
            TenantsOrder.State => filteredSettings.OrderBy(settings => settings.State),
            _ => filteredSettings.OrderByDescending(settings => settings.Name),
        }).ToList();

        var results = sortedSettings
            .Skip(pager.GetStartIndex())
            .Take(pager.PageSize)
            .Select(settings =>
            {
                var entry = new ShellSettingsEntry
                {
                    Category = settings["Category"],
                    Description = settings["Description"],
                    Name = settings.Name,
                    ShellSettings = settings,
                };

                if (settings.IsUninitialized() && !string.IsNullOrEmpty(settings["Secret"]))
                {
                    entry.Token = dataProtector.Protect(settings["Secret"], _clock.UtcNow.Add(new TimeSpan(24, 0, 0)));
                }

                return entry;
            }).ToList();

        // Maintain previous route data when generating page links
        var routeData = new RouteData();
        routeData.Values.Add("Options.Status", options.Status);
        routeData.Values.Add("Options.OrderBy", options.OrderBy);

        if (!string.IsNullOrEmpty(options.Category))
        {
            routeData.Values.TryAdd("Options.Category", options.Category);
        }

        if (!string.IsNullOrEmpty(options.Search))
        {
            routeData.Values.TryAdd("Options.Search", options.Search);
        }

        var pagerShape = await _shapeFactory.PagerAsync(pager, sortedSettings.Count, routeData);

        var model = new AdminIndexViewModel
        {
            ShellSettingsEntries = results,
            Options = options,
            Pager = pagerShape,
        };

        // We populate the SelectLists
        model.Options.TenantsCategories = allSettings
            .OrderBy(settings => settings.Name)
            .GroupBy(settings => settings["Category"])
            .Where(group => !string.IsNullOrEmpty(group.Key))
            .Select(group => new SelectListItem(group.Key, group.Key, string.Equals(options.Category, group.Key, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        model.Options.TenantsCategories.Insert(0, new SelectListItem(
            S["All"],
            string.Empty,
            selected: string.IsNullOrEmpty(options.Category)));

        model.Options.TenantsStates =
        [
            new SelectListItem() { Text = S["All states"], Value = nameof(TenantsState.All) },
            new SelectListItem() { Text = S["Running"], Value = nameof(TenantsState.Running) },
            new SelectListItem() { Text = _localizerFactory.Localize(CommonLocalizationSources.DisabledState), Value = nameof(TenantsState.Disabled) },
            new SelectListItem() { Text = S["Uninitialized"], Value = nameof(TenantsState.Uninitialized) },
        ];

        model.Options.TenantsSorts =
        [
            new SelectListItem() { Text = _localizerFactory.Localize(CommonLocalizationSources.Name), Value = nameof(TenantsOrder.Name) },
            new SelectListItem() { Text = S["State"], Value = nameof(TenantsOrder.State) },
        ];

        model.Options.TenantsBulkAction =
        [
            new SelectListItem() { Text = S["Disable"], Value = nameof(TenantsBulkAction.Disable) },
            new SelectListItem() { Text = S["Enable"], Value = nameof(TenantsBulkAction.Enable) },
        ];

        // The category, state and sort filters render at the end of the toolbar, next to the bulk actions.
        var filters = await _shapeFactory.CreateAsync("TenantsFilters", Arguments.From(new
        {
            Options = model.Options,
        }));

        // The AdminList shape renders the tenants with the configured layout (List, Grid, ...).
        model.List = new AdminListContext<ShellSettingsEntry>
        {
            Source = model.ShellSettingsEntries,
            ToolbarActions = filters,
            Pager = model.Pager,
        };

        return View(model);
    }

    [HttpPost, ActionName("Index")]
    [FormValueRequired("submit.Filter")]
    public ActionResult IndexFilterPOST(AdminIndexViewModel model)
        => RedirectToAction("Index", new RouteValueDictionary
        {
            { "Options.Category", model.Options.Category },
            { "Options.Status", model.Options.Status },
            { "Options.OrderBy", model.Options.OrderBy },
            { "Options.Search", model.Options.Search },
            { "Options.TenantsStates", model.Options.TenantsStates },
        });

    [HttpPost]
    [FormValueRequired("submit.BulkAction")]
    public async Task<IActionResult> Index(BulkActionViewModel model)
    {
        if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageTenants))
        {
            return Forbid();
        }

        if (!_currentShellSettings.IsDefaultShell())
        {
            return Forbid();
        }

        if (model.BulkAction.ToString() == nameof(TenantsBulkAction.Remove) && !_tenantsOptions.TenantRemovalAllowed)
        {
            return Forbid();
        }

        var allSettings = _shellHost.GetAllSettings();

        foreach (var tenantName in model.TenantNames ?? [])
        {
            if (!_shellHost.TryGetSettings(tenantName, out var shellSettings))
            {
                break;
            }

            switch (model.BulkAction.ToString())
            {
                case "Disable":
                    if (shellSettings.IsDefaultShell())
                    {
                        await _notifier.WarningAsync(H["You cannot disable the default tenant."]);
                    }
                    else if (!shellSettings.IsRunning())
                    {
                        await _notifier.WarningAsync(H["The tenant '{0}' is already disabled.", shellSettings.Name]);
                    }
                    else
                    {
                        await _shellHost.UpdateShellSettingsAsync(shellSettings.AsDisabled());
                    }

                    break;

                case "Enable":
                    if (!shellSettings.IsDisabled())
                    {
                        await _notifier.WarningAsync(H["The tenant '{0}' is already enabled.", shellSettings.Name]);
                    }
                    else
                    {
                        await _shellHost.UpdateShellSettingsAsync(shellSettings.AsRunning());
                    }

                    break;

                default:
                    break;
            }
        }

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Create()
    {
        if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageTenants))
        {
            return Forbid();
        }

        if (!_currentShellSettings.IsDefaultShell())
        {
            return Forbid();
        }

        var recipeCollections = await Task.WhenAll(_recipeHarvesters.Select(x => x.HarvestRecipesAsync()));
        var recipes = recipeCollections.SelectMany(x => x).Where(x => x.IsSetupRecipe).OrderBy(r => r.DisplayName).ToArray();

        // Creates a default shell settings based on the configuration.
        using var shellSettings = _shellSettingsManager
            .CreateDefaultSettings()
            .AsUninitialized()
            .AsDisposable();

        var currentFeatureProfiles = shellSettings.GetFeatureProfiles();
        var featureProfiles = await GetFeatureProfilesAsync(currentFeatureProfiles);

        var model = new EditTenantViewModel
        {
            Recipes = recipes,
            RequestUrlHost = shellSettings.RequestUrlHost,
            RequestUrlPrefix = shellSettings.RequestUrlPrefix,
            RecipeName = shellSettings["RecipeName"],
            FeatureProfiles = currentFeatureProfiles,
            FeatureProfilesItems = featureProfiles,
            DatabaseProvider = shellSettings["DatabaseProvider"],
            ConnectionString = shellSettings["ConnectionString"],
            TablePrefix = shellSettings["TablePrefix"],
            Schema = shellSettings["Schema"],
            RequireTablePrefix = _tenantsOptions.RequireTablePrefix,
            HasTablePrefixPattern = !string.IsNullOrWhiteSpace(_tenantsOptions.TablePrefixPattern),
            HasSchemaPattern = !string.IsNullOrWhiteSpace(_tenantsOptions.SchemaPattern),
        };

        ApplyPresetDatabaseConfiguration(model);
        ApplyConfiguredDatabasePatterns(model);

        model.Recipes = recipes;

        model.Editor = await _tenantDisplayManager.BuildEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: true);

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Create(EditTenantViewModel model, string action)
    {
        if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageTenants))
        {
            return Forbid();
        }

        if (!_currentShellSettings.IsDefaultShell())
        {
            return Forbid();
        }

        // Binds the fields of the editor before the database presets are applied to the model.
        await _tenantDisplayManager.UpdateEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: true);

        model.RequireTablePrefix = _tenantsOptions.RequireTablePrefix;
        model.HasTablePrefixPattern = !string.IsNullOrWhiteSpace(_tenantsOptions.TablePrefixPattern);
        model.HasSchemaPattern = !string.IsNullOrWhiteSpace(_tenantsOptions.SchemaPattern);
        ApplyPresetDatabaseConfiguration(model);
        ApplyConfiguredDatabasePatterns(model);

        if (ModelState.IsValid)
        {
            try
            {
                await ValidateViewModelAsync(model, true);
            }
            catch (Exception ex) when (!ex.IsFatal())
            {
                _logger.LogError(ex, "An error occurred while validating the tenant '{TenantName}'.", model.Name);
                ModelState.AddModelError(string.Empty, S["An error occurred while validating the tenant database settings."]);
            }
        }

        if (ModelState.IsValid)
        {
            try
            {
                // Creates a default shell settings based on the configuration.
                using var shellSettings = _shellSettingsManager
                    .CreateDefaultSettings()
                    .AsUninitialized()
                    .AsDisposable();

                shellSettings.Name = model.Name;
                shellSettings.RequestUrlHost = model.RequestUrlHost;
                shellSettings.RequestUrlPrefix = model.RequestUrlPrefix;

                shellSettings["Category"] = model.Category;
                shellSettings["Description"] = model.Description;
                shellSettings["ConnectionString"] = model.ConnectionString;
                shellSettings["TablePrefix"] = model.TablePrefix;
                shellSettings["Schema"] = model.Schema;
                shellSettings["DatabaseProvider"] = model.DatabaseProvider;
                shellSettings["Secret"] = Guid.NewGuid().ToString();
                shellSettings["RecipeName"] = model.RecipeName;
                shellSettings["FeatureProfile"] = string.Join(',', model.FeatureProfiles ?? []);

                await _shellHost.UpdateShellSettingsAsync(shellSettings);

                if (action == CreateAndSetupValue)
                {
                    var dataProtector = _dataProtectorProvider.CreateProtector("Tokens").ToTimeLimitedDataProtector();

                    var entry = new ShellSettingsEntry
                    {
                        Name = shellSettings.Name,
                        ShellSettings = shellSettings,
                        Token = dataProtector.Protect(shellSettings["Secret"], _clock.UtcNow.Add(new TimeSpan(24, 0, 0))),
                    };

                    return Redirect(HttpContext.GetEncodedUrl(entry));
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex) when (!ex.IsFatal())
            {
                _logger.LogError(ex, "An error occurred while saving the tenant '{TenantName}'.", model.Name);
                ModelState.AddModelError(string.Empty, S["An error occurred while saving the tenant settings."]);
            }
        }

        var recipeCollections = await Task.WhenAll(_recipeHarvesters.Select(x => x.HarvestRecipesAsync()));
        var recipes = recipeCollections.SelectMany(x => x).Where(x => x.IsSetupRecipe).OrderBy(r => r.DisplayName).ToArray();
        model.Recipes = recipes;
        model.FeatureProfilesItems = await GetFeatureProfilesAsync(model.FeatureProfiles);

        // The editor is built from the model reinitialized to be displayed again.
        model.Editor = await _tenantDisplayManager.BuildEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: true);

        // If we got this far, something failed, redisplay form
        return View(model);
    }

    public async Task<IActionResult> Edit(string id)
    {
        if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageTenants))
        {
            return Forbid();
        }

        if (!_currentShellSettings.IsDefaultShell())
        {
            return Forbid();
        }

        if (!_shellHost.TryGetSettings(id, out var shellSettings))
        {
            return NotFound();
        }

        var currentFeatureProfiles = shellSettings.GetFeatureProfiles();

        var featureProfiles = await GetFeatureProfilesAsync(currentFeatureProfiles);

        var model = new EditTenantViewModel
        {
            Category = shellSettings["Category"],
            Description = shellSettings["Description"],
            Name = shellSettings.Name,
            RequestUrlHost = shellSettings.RequestUrlHost,
            RequestUrlPrefix = shellSettings.RequestUrlPrefix,
            FeatureProfiles = currentFeatureProfiles,
            FeatureProfilesItems = featureProfiles,
            RequireTablePrefix = _tenantsOptions.RequireTablePrefix,
            HasTablePrefixPattern = !string.IsNullOrWhiteSpace(_tenantsOptions.TablePrefixPattern),
            HasSchemaPattern = !string.IsNullOrWhiteSpace(_tenantsOptions.SchemaPattern),
        };

        // The user can change the 'preset' database information only if the
        // tenant has not been initialized yet
        if (shellSettings.IsUninitialized())
        {
            var recipeCollections = await Task.WhenAll(_recipeHarvesters.Select(x => x.HarvestRecipesAsync()));
            var recipes = recipeCollections.SelectMany(x => x).Where(x => x.IsSetupRecipe).OrderBy(r => r.DisplayName).ToArray();
            model.Recipes = recipes;

            model.DatabaseProvider = shellSettings["DatabaseProvider"];
            model.TablePrefix = shellSettings["TablePrefix"];
            model.Schema = shellSettings["Schema"];
            model.ConnectionString = GetDisplayedConnectionString(shellSettings["ConnectionString"]);
            model.RecipeName = shellSettings["RecipeName"];
            ApplyPresetDatabaseConfiguration(model);
            ApplyConfiguredDatabasePatterns(model);
            model.CanEditDatabasePresets = !model.DatabaseConfigurationPreset;
        }

        model.Editor = await _tenantDisplayManager.BuildEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: false);

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(EditTenantViewModel model)
    {
        if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageTenants))
        {
            return Forbid();
        }

        if (!_currentShellSettings.IsDefaultShell())
        {
            return Forbid();
        }

        if (!_shellHost.TryGetSettings(model.Name, out var shellSettings))
        {
            return NotFound();
        }

        // Binds the fields of the editor before the stored connection string and the database presets are applied to the model.
        await _tenantDisplayManager.UpdateEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: false);

        if (shellSettings.IsUninitialized())
        {
            model.ConnectionString = TenantConnectionStringRedactor.RestoreIfRedacted(shellSettings["ConnectionString"], model.ConnectionString);
        }

        model.RequireTablePrefix = _tenantsOptions.RequireTablePrefix;
        model.HasTablePrefixPattern = !string.IsNullOrWhiteSpace(_tenantsOptions.TablePrefixPattern);
        model.HasSchemaPattern = !string.IsNullOrWhiteSpace(_tenantsOptions.SchemaPattern);
        ApplyPresetDatabaseConfiguration(model);
        ApplyConfiguredDatabasePatterns(model);

        if (ModelState.IsValid)
        {
            try
            {
                await ValidateViewModelAsync(model, false);
            }
            catch (Exception ex) when (!ex.IsFatal())
            {
                _logger.LogError(ex, "An error occurred while validating the tenant '{TenantName}'.", model.Name);
                ModelState.AddModelError(string.Empty, S["An error occurred while validating the tenant database settings."]);
            }
        }

        if (ModelState.IsValid)
        {
            try
            {
                shellSettings["Description"] = model.Description;
                shellSettings["Category"] = model.Category;
                shellSettings.RequestUrlPrefix = model.RequestUrlPrefix;
                shellSettings.RequestUrlHost = model.RequestUrlHost;
                shellSettings["FeatureProfile"] = string.Join(',', model.FeatureProfiles ?? []);

                // The user can change the 'preset' database information only if the
                // tenant has not been initialized yet
                if (shellSettings.IsUninitialized())
                {
                    shellSettings["DatabaseProvider"] = model.DatabaseProvider;
                    shellSettings["TablePrefix"] = model.TablePrefix;
                    shellSettings["Schema"] = model.Schema;
                    shellSettings["ConnectionString"] = model.ConnectionString;
                    shellSettings["RecipeName"] = model.RecipeName;
                    shellSettings["Secret"] = Guid.NewGuid().ToString();
                }

                await _shellHost.UpdateShellSettingsAsync(shellSettings);

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex) when (!ex.IsFatal())
            {
                _logger.LogError(ex, "An error occurred while saving the tenant '{TenantName}'.", model.Name);
                ModelState.AddModelError(string.Empty, S["An error occurred while saving the tenant settings."]);
            }
        }

        // If we got this far, something failed. Reinitialize the model and re-display form.

        // The user can change the 'preset' database information only if the
        // tenant has not been initialized yet
        if (shellSettings.IsUninitialized())
        {
            model.DatabaseProvider = shellSettings["DatabaseProvider"];
            model.TablePrefix = shellSettings["TablePrefix"];
            model.Schema = shellSettings["Schema"];
            model.ConnectionString = GetDisplayedConnectionString(shellSettings["ConnectionString"]);
            model.RecipeName = shellSettings["RecipeName"];
            ApplyPresetDatabaseConfiguration(model);
            ApplyConfiguredDatabasePatterns(model);
            model.CanEditDatabasePresets = !model.DatabaseConfigurationPreset;
        }

        var recipeCollections = await Task.WhenAll(_recipeHarvesters.Select(x => x.HarvestRecipesAsync()));
        var recipes = recipeCollections.SelectMany(x => x).Where(x => x.IsSetupRecipe).OrderBy(r => r.DisplayName).ToArray();
        model.Recipes = recipes;
        model.FeatureProfilesItems = await GetFeatureProfilesAsync(model.FeatureProfiles);

        // The editor is built from the model reinitialized to be displayed again.
        model.Editor = await _tenantDisplayManager.BuildEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: false);

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Disable(string id)
    {
        if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageTenants))
        {
            return Forbid();
        }

        if (!_currentShellSettings.IsDefaultShell())
        {
            return Forbid();
        }

        if (!_shellHost.TryGetSettings(id, out var shellSettings))
        {
            return NotFound();
        }

        if (shellSettings.IsDefaultShell())
        {
            await _notifier.ErrorAsync(H["You cannot disable the default tenant."]);
            return RedirectToAction(nameof(Index));
        }

        if (!shellSettings.IsRunning())
        {
            await _notifier.ErrorAsync(H["You can only disable a running tenant."]);
            return RedirectToAction(nameof(Index));
        }

        await _shellHost.UpdateShellSettingsAsync(shellSettings.AsDisabled());

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Enable(string id)
    {
        if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageTenants))
        {
            return Forbid();
        }

        if (!_currentShellSettings.IsDefaultShell())
        {
            return Forbid();
        }

        if (!_shellHost.TryGetSettings(id, out var shellSettings))
        {
            return NotFound();
        }

        if (!shellSettings.IsDisabled())
        {
            await _notifier.ErrorAsync(H["You can only enable a disabled tenant."]);
            return RedirectToAction(nameof(Index));
        }

        await _shellHost.UpdateShellSettingsAsync(shellSettings.AsRunning());

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Reload(string id)
    {
        if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageTenants))
        {
            return Forbid();
        }

        if (!_currentShellSettings.IsDefaultShell())
        {
            return Forbid();
        }

        if (!_shellHost.TryGetSettings(id, out var shellSettings))
        {
            return NotFound();
        }

        // Generating routes can fail while the tenant is recycled as routes can use services.
        // It could be fixed by waiting for the next request or the end of the current one
        // to actually release the tenant. Right now we render the url before recycling the tenant.

        var redirectUrl = Url.Action(nameof(Index));

        await _shellHost.ReloadShellContextAsync(shellSettings);

        return Redirect(redirectUrl);
    }

    [HttpPost]
    public async Task<IActionResult> Remove(string id)
    {
        if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageTenants) || !_tenantsOptions.TenantRemovalAllowed)
        {
            return Forbid();
        }

        if (!_currentShellSettings.IsDefaultShell())
        {
            return Forbid();
        }

        if (!_shellHost.TryGetSettings(id, out var shellSettings))
        {
            return NotFound();
        }

        if (!shellSettings.IsRemovable())
        {
            await _notifier.ErrorAsync(H["You can only remove a 'Disabled' or 'Uninitialized' tenant."]);
            return RedirectToAction(nameof(Index));
        }

        var context = await _shellRemovalManager.RemoveAsync(shellSettings);
        if (!context.Success)
        {
            await _notifier.ErrorAsync(H["An error occurred while removing the tenant '{0}'. {1}", id, context.ErrorMessage]);
        }
        else
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("The tenant '{TenantName}' was removed.", shellSettings.Name);
            }

            await _notifier.SuccessAsync(H["The tenant '{0}' was removed. See the log file for more info.", shellSettings.Name]);
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<List<SelectListItem>> GetFeatureProfilesAsync(IEnumerable<string> currentFeatureProfiles)
    {
        var featureProfiles = (await _featureProfilesService.GetFeatureProfilesAsync())
            .Select(x => new SelectListItem(x.Value.Name ?? x.Key, x.Key, currentFeatureProfiles != null && currentFeatureProfiles.Contains(x.Key)))
            .ToList();

        return featureProfiles;
    }

    private async Task ValidateViewModelAsync(EditTenantViewModel model, bool isNewTenant)
    {
        model.IsNewTenant = isNewTenant;

        ModelState.AddModelErrors(await _tenantValidator.ValidateAsync(model));
    }

    private void ApplyPresetDatabaseConfiguration(EditTenantViewModel model)
    {
        model.DatabaseProviderPreset = false;
        model.DatabaseConfigurationPreset = false;

        // Read from the root application configuration, not from the current
        // shell settings which may have tenant-specific overrides (e.g., the
        // Default tenant was set up with SQLite while root config says SqlConnection).
        using var defaultSettings = _shellSettingsManager.CreateDefaultSettings().AsDisposable();
        var databaseProvider = defaultSettings["DatabaseProvider"];

        if (string.IsNullOrEmpty(databaseProvider) ||
            !_databaseProviderLookup.TryGetValue(databaseProvider, out var provider))
        {
            return;
        }

        model.DatabaseProviderPreset = true;
        model.DatabaseProvider = databaseProvider;

        var connectionString = defaultSettings["ConnectionString"];
        if (!provider.HasConnectionString || !string.IsNullOrWhiteSpace(connectionString))
        {
            model.DatabaseConfigurationPreset = true;
            model.ConnectionString = connectionString;
            model.Schema = defaultSettings["Schema"];
        }
    }

    private static string GetDisplayedConnectionString(string connectionString) =>
        TenantConnectionStringRedactor.RedactPassword(connectionString);

    private void ApplyConfiguredDatabasePatterns(EditTenantViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Name))
        {
            model.ResolvedTablePrefix = model.HasTablePrefixPattern ? string.Empty : model.TablePrefix;
            model.ResolvedSchema = model.HasSchemaPattern ? string.Empty : model.Schema;
            return;
        }

        var databasePatternResolution = _tenantDatabasePatternResolver.Apply(model);
        model.ResolvedTablePrefix = databasePatternResolution.TablePrefix;
        model.ResolvedSchema = databasePatternResolution.Schema;
    }
}
