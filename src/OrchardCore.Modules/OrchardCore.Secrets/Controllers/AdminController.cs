using OrchardCore.Localization;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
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
using OrchardCore.Navigation;
using OrchardCore.Routing;
using OrchardCore.Secrets.ViewModels;

namespace OrchardCore.Secrets.Controllers;

[Admin("Secrets/{action}/{name?}", "Secrets{action}")]
public sealed class AdminController : Controller
{
    private readonly IStringLocalizerFactory _localizerFactory;

    private const string OptionsSearch = "Options.Search";
    private const string OptionsStatus = "Options.Status";
    private const string OptionsType = "Options.Type";

    private readonly ISecretManager _secretManager;
    private readonly IEnumerable<ISecretTypeProvider> _secretTypeProviders;
    private readonly IAuthorizationService _authorizationService;
    private readonly INotifier _notifier;
    private readonly IShapeFactory _shapeFactory;
    private readonly PagerOptions _pagerOptions;
    private readonly IDisplayManager<SecretEditViewModel> _secretDisplayManager;
    private readonly IUpdateModelAccessor _updateModelAccessor;

    internal readonly IStringLocalizer S;
    internal readonly IHtmlLocalizer H;

    public AdminController(
        ISecretManager secretManager,
        IEnumerable<ISecretTypeProvider> secretTypeProviders,
        IAuthorizationService authorizationService,
        INotifier notifier,
        IShapeFactory shapeFactory,
        IOptionsMonitor<PagerOptions> pagerOptions,
        IStringLocalizer<AdminController> stringLocalizer,
        IHtmlLocalizer<AdminController> htmlLocalizer,
        IDisplayManager<SecretEditViewModel> secretDisplayManager,
        IUpdateModelAccessor updateModelAccessor,
        IStringLocalizerFactory localizerFactory)
    {
        _localizerFactory = localizerFactory;
        _secretManager = secretManager;
        _secretTypeProviders = secretTypeProviders;
        _authorizationService = authorizationService;
        _notifier = notifier;
        _shapeFactory = shapeFactory;
        _pagerOptions = pagerOptions.CurrentValue;
        S = stringLocalizer;
        H = htmlLocalizer;
        _secretDisplayManager = secretDisplayManager;
        _updateModelAccessor = updateModelAccessor;
    }

    public async Task<IActionResult> Index(SecretIndexOptions options, PagerParameters pagerParameters)
    {
        if (!await _authorizationService.AuthorizeAsync(User, SecretsPermissions.ViewSecrets))
        {
            return Forbid();
        }

        options ??= new SecretIndexOptions();

        var canManage = await _authorizationService.AuthorizeAsync(User, SecretsPermissions.ManageSecrets);
        var providers = _secretTypeProviders.ToList();

        var allSecrets = (await _secretManager.GetSecretInfosAsync())
            .Select(info =>
            {
                var type = GetSimpleTypeName(info.Type);

                return new SecretListEntry
                {
                    Name = info.Name,
                    Store = info.Store,
                    Type = type,
                    TypeDisplayName = providers.FirstOrDefault(p => p.Name.Equals(type, StringComparison.OrdinalIgnoreCase))?.DisplayName ?? type,
                    Description = info.Description,
                    CreatedUtc = info.CreatedUtc,
                    UpdatedUtc = info.UpdatedUtc,
                    ExpiresUtc = info.ExpiresUtc,
                    CanManage = canManage,
                };
            })
            .ToList();

        IEnumerable<SecretListEntry> secrets = allSecrets;

        if (!string.IsNullOrWhiteSpace(options.Search))
        {
            var search = options.Search.Trim();

            secrets = secrets.Where(secret =>
                Contains(secret.Name, search) ||
                Contains(secret.Description, search) ||
                Contains(secret.Store, search) ||
                Contains(secret.TypeDisplayName, search));
        }

        secrets = options.Status switch
        {
            SecretStatusFilter.Expired => secrets.Where(secret => secret.IsExpired),
            SecretStatusFilter.ExpiringSoon => secrets.Where(secret => secret.IsExpiringSoon),
            SecretStatusFilter.NeverExpires => secrets.Where(secret => !secret.ExpiresUtc.HasValue),
            _ => secrets,
        };

        if (!string.IsNullOrEmpty(options.Type))
        {
            secrets = secrets.Where(secret => secret.Type.Equals(options.Type, StringComparison.OrdinalIgnoreCase));
        }

        var filtered = secrets
            .OrderBy(secret => secret.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(secret => secret.Store, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var pager = new Pager(pagerParameters, _pagerOptions);

        // Maintain previous route data when generating page links.
        var routeData = new RouteData(GetFilterRouteValues(options));

        options.Statuses =
        [
            new SelectListItem(S["All"], nameof(SecretStatusFilter.All)),
            new SelectListItem(S["Expired"], nameof(SecretStatusFilter.Expired)),
            new SelectListItem(S["Expires within 30 days"], nameof(SecretStatusFilter.ExpiringSoon)),
            new SelectListItem(S["Never expires"], nameof(SecretStatusFilter.NeverExpires)),
        ];

        options.Types =
        [
            new SelectListItem(S["All types"], string.Empty),
            .. providers
                .OrderBy(provider => provider.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                .Select(provider => new SelectListItem(provider.DisplayName, provider.Name)),
        ];

        options.BulkActions =
        [
            new SelectListItem(_localizerFactory.Localize(CommonLocalizationSources.Delete), nameof(SecretsBulkAction.Remove)),
        ];

        var model = new SecretIndexViewModel
        {
            Options = options,

            // The AdminList shape renders the secrets with the configured layout (List, Grid) and actions layout
            // (Buttons, Menu); the expiration and type filters sit at the end of its toolbar.
            List = new AdminListContext<SecretListEntry>
            {
                Source = filtered.Skip(pager.GetStartIndex()).Take(pager.PageSize).ToList(),
                Pager = await _shapeFactory.PagerAsync(pager, filtered.Count, routeData),
                BulkActions = canManage ? options.BulkActions : [],
                ShowSelectAll = canManage,
                ToolbarActions = await _shapeFactory.CreateAsync("SecretsFilters", Arguments.From(new
                {
                    Options = options,
                })),
            },
            ExpiredCount = allSecrets.Count(secret => secret.IsExpired),
            ExpiringCount = allSecrets.Count(secret => secret.IsExpiringSoon),
            AvailableTypes = providers.Select(p => new SecretTypeViewModel
            {
                Name = p.Name,
                DisplayName = p.DisplayName,
                Description = p.Description,
            }).ToList(),
        };

        return View(model);
    }

    [HttpPost]
    [ActionName(nameof(Index))]
    [FormValueRequired("submit.Filter")]
    public ActionResult IndexFilterPost(SecretIndexViewModel model)
        => RedirectToAction(nameof(Index), GetFilterRouteValues(model.Options ?? new SecretIndexOptions()));

    [HttpPost]
    [ActionName(nameof(Index))]
    [FormValueRequired("submit.BulkAction")]
    public async Task<IActionResult> IndexBulkActionPost(SecretIndexOptions options, IEnumerable<string> itemIds)
    {
        if (!await _authorizationService.AuthorizeAsync(User, SecretsPermissions.ManageSecrets))
        {
            return Forbid();
        }

        if (itemIds?.Any() == true)
        {
            switch (options.BulkAction)
            {
                case SecretsBulkAction.None:
                    break;

                case SecretsBulkAction.Remove:
                    var infos = (await _secretManager.GetSecretInfosAsync()).ToList();
                    var removed = 0;

                    foreach (var itemId in itemIds)
                    {
                        if (!SecretEntryId.TryParse(itemId, out var store, out var name))
                        {
                            continue;
                        }

                        var info = infos.FirstOrDefault(info =>
                            info.Name.Equals(name, StringComparison.OrdinalIgnoreCase) &&
                            info.Store.Equals(store, StringComparison.OrdinalIgnoreCase));

                        if (info is null)
                        {
                            continue;
                        }

                        await _secretManager.RemoveSecretAsync(info.Name, info.Store);
                        removed++;
                    }

                    await _notifier.SuccessAsync(H.Plural(removed, "1 secret was deleted.", "{0} secrets were deleted."));
                    break;

                default:
                    return BadRequest();
            }
        }

        return RedirectToAction(nameof(Index), GetFilterRouteValues(options));
    }

    public async Task<IActionResult> Create(string type, string name)
    {
        if (!await _authorizationService.AuthorizeAsync(User, SecretsPermissions.ManageSecrets))
        {
            return Forbid();
        }

        // If no type specified, redirect to Index (type selection is handled via modal)
        if (string.IsNullOrEmpty(type))
        {
            return RedirectToAction(nameof(Index));
        }

        // Find the provider for this type
        var provider = _secretTypeProviders.FirstOrDefault(p => p.Name.Equals(type, StringComparison.OrdinalIgnoreCase));
        if (provider == null)
        {
            return NotFound();
        }

        var model = new SecretEditViewModel
        {
            IsNew = true,
            Name = name?.Trim(),
            SecretType = provider.Name,
            SecretTypeDisplayName = provider.DisplayName,
            AvailableStores = _secretManager.GetStores()
                .Where(s => !s.IsReadOnly)
                .Select(s => s.Name)
                .ToList(),
            // Set defaults for X509Secret
            X509StoreLocation = "CurrentUser",
            X509StoreName = "My",
        };
        model.Store = model.AvailableStores.FirstOrDefault();

        model.Editor = await _secretDisplayManager.BuildEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: true);

        return View(nameof(Edit), model);
    }

    /// <summary>
    /// Renders the options of the secrets of a type, so that an editor can reload them after a secret was created.
    /// </summary>
    public async Task<IActionResult> SelectOptions(string type)
    {
        if (!await _authorizationService.AuthorizeAsync(User, SecretsPermissions.ViewSecrets))
        {
            return Forbid();
        }

        return ViewComponent("SelectSecret", new
        {
            selectedSecret = (string)null,
            htmlId = "SecretName",
            htmlName = "SecretName",
            secretTypes = new[] { string.IsNullOrEmpty(type) ? nameof(TextSecret) : type },
            required = false,
        });
    }

    [HttpPost]
    [ActionName(nameof(Create))]
    public async Task<IActionResult> CreatePost(SecretEditViewModel model)
    {
        if (!await _authorizationService.AuthorizeAsync(User, SecretsPermissions.ManageSecrets))
        {
            return Forbid();
        }

        // Find the provider for this type
        var provider = _secretTypeProviders.FirstOrDefault(p => p.Name.Equals(model.SecretType, StringComparison.OrdinalIgnoreCase));
        if (provider == null)
        {
            return NotFound();
        }

        model.IsNew = true;
        model.SecretTypeDisplayName = provider.DisplayName;
        model.AvailableStores = _secretManager.GetStores()
            .Where(s => !s.IsReadOnly)
            .Select(s => s.Name)
            .ToList();

        model.Editor = await _secretDisplayManager.UpdateEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: true);

        // Check if secret already exists
        var infos = await _secretManager.GetSecretInfosAsync();
        if (infos.Any(info => info.Name.Equals(model.Name, StringComparison.OrdinalIgnoreCase)))
        {
            ModelState.AddModelError(nameof(model.Name), S["A secret with this name already exists."]);
        }

        // Validate type-specific requirements
        ValidateSecretModel(model, default);

        if (ModelState.IsValid)
        {
            var secret = CreateSecretFromModel(model, default);
            var options = new SecretSaveOptions
            {
                Description = model.Description,
                ExpiresUtc = model.ExpiresUtc,
            };
            await SaveSecretAsync(model.Name, secret, model.Store, options);
            await _notifier.SuccessAsync(H["Secret created successfully."]);
            return RedirectToAction(nameof(Index));
        }

        return View(nameof(Edit), model);
    }

    public async Task<IActionResult> Edit(string name, string store)
    {
        if (!await _authorizationService.AuthorizeAsync(User, SecretsPermissions.ManageSecrets))
        {
            return Forbid();
        }

        if (string.IsNullOrEmpty(name))
        {
            return NotFound();
        }

        var secretInfo = await FindSecretInfoAsync(name, store);

        if (secretInfo == null)
        {
            return NotFound();
        }

        var typeName = GetSimpleTypeName(secretInfo.Type);
        var provider = _secretTypeProviders.FirstOrDefault(p => p.Name.Equals(typeName, StringComparison.OrdinalIgnoreCase));
        if (provider == null)
        {
            return NotFound();
        }

        // Get the actual secret to populate form values
        var secret = await _secretManager.GetSecretAsync(secretInfo.Name, secretInfo.Store);
        if (secret is null)
        {
            return NotFound();
        }

        var model = new SecretEditViewModel
        {
            IsNew = false,
            Name = secretInfo.Name,
            Store = secretInfo.Store,
            SecretType = typeName,
            SecretTypeDisplayName = provider.DisplayName,
            ExpiresUtc = secretInfo.ExpiresUtc,
            Description = secretInfo.Description,
            AvailableStores = _secretManager.GetStores()
                .Where(s => !s.IsReadOnly)
                .Select(s => s.Name)
                .ToList(),
        };

        // Populate type-specific fields from secret
        PopulateModelFromSecret(model, secret);

        model.Editor = await _secretDisplayManager.BuildEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: false);

        return View(model);
    }

    [HttpPost]
    [ActionName(nameof(Edit))]
    public async Task<IActionResult> EditPost(SecretEditViewModel model, string name, [FromQuery] string store)
    {
        if (!await _authorizationService.AuthorizeAsync(User, SecretsPermissions.ManageSecrets))
        {
            return Forbid();
        }

        var info = await FindSecretInfoAsync(name, store);
        if (info == null || !string.Equals(info.Store, model.Store, StringComparison.OrdinalIgnoreCase) ||
            GetSimpleTypeName(info.Type) != model.SecretType)
        {
            return BadRequest();
        }

        var typeName = GetSimpleTypeName(info.Type);
        var provider = _secretTypeProviders.FirstOrDefault(p => p.Name.Equals(typeName, StringComparison.OrdinalIgnoreCase));
        if (provider == null)
        {
            return NotFound();
        }

        // Get existing secret
        var existingSecret = await _secretManager.GetSecretAsync(info.Name, info.Store);
        if (existingSecret is null)
        {
            return NotFound();
        }

        model.SecretTypeDisplayName = provider.DisplayName;
        model.IsNew = false;
        model.AvailableStores = _secretManager.GetStores()
            .Where(s => !s.IsReadOnly)
            .Select(s => s.Name)
            .ToList();

        model.Editor = await _secretDisplayManager.UpdateEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: false);

        // Validate type-specific requirements
        ValidateSecretModel(model, existingSecret);

        if (ModelState.IsValid)
        {
            var secret = CreateSecretFromModel(model, existingSecret);
            var options = new SecretSaveOptions
            {
                Description = model.Description,
                ExpiresUtc = model.ExpiresUtc,
            };
            await SaveSecretAsync(name, secret, model.Store, options);
            await _notifier.SuccessAsync(H["Secret updated successfully."]);
            return RedirectToAction(nameof(Index));
        }

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(string name, [FromQuery] string store)
    {
        if (!await _authorizationService.AuthorizeAsync(User, SecretsPermissions.ManageSecrets))
        {
            return Forbid();
        }

        if (string.IsNullOrEmpty(name))
        {
            return NotFound();
        }

        var info = await FindSecretInfoAsync(name, store);
        if (info == null)
        {
            return NotFound();
        }

        await _secretManager.RemoveSecretAsync(info.Name, info.Store);
        await _notifier.SuccessAsync(H["Secret deleted successfully."]);

        return RedirectToAction(nameof(Index));
    }

    private void ValidateSecretModel(SecretEditViewModel model, Secret existingSecret)
    {
        var isNew = existingSecret is null;

        if (!_secretManager.GetStores().Any(s => !s.IsReadOnly && s.Name.Equals(model.Store, StringComparison.OrdinalIgnoreCase)))
        {
            ModelState.AddModelError(nameof(model.Store), S["Select a writable secret store."]);
        }

        switch (model.SecretType)
        {
            case nameof(TextSecret):
                if (isNew && string.IsNullOrEmpty(model.TextValue))
                {
                    ModelState.AddModelError(nameof(model.TextValue), S["The secret value is required."]);
                }

                break;

            case nameof(X509Secret) when model.X509Source == X509SecretSource.Pem:
                if (string.IsNullOrWhiteSpace(model.X509CertificatePem))
                {
                    ModelState.AddModelError(nameof(model.X509CertificatePem), S["The certificate is required."]);
                    break;
                }

                var secret = CreateX509Secret(model, existingSecret.Value as X509Secret);
                using (var certificate = secret.GetCertificate())
                {
                    if (certificate is null)
                    {
                        ModelState.AddModelError(nameof(model.X509CertificatePem), S["The certificate could not be loaded. Provide a PEM-encoded certificate and, optionally, its unencrypted PEM-encoded private key."]);
                    }
                }

                break;

            case nameof(X509Secret):
                if (string.IsNullOrEmpty(model.X509Thumbprint))
                {
                    ModelState.AddModelError(nameof(model.X509Thumbprint), S["The certificate thumbprint is required."]);
                }

                break;
        }
    }

    private async Task<SecretInfo> FindSecretInfoAsync(string name, string store)
    {
        var infos = await _secretManager.GetSecretInfosAsync();
        var matches = infos.Where(info => info.Name.Equals(name, StringComparison.OrdinalIgnoreCase) &&
            (string.IsNullOrEmpty(store) || info.Store.Equals(store, StringComparison.OrdinalIgnoreCase))).ToList();

        return matches.Count == 1 ? matches[0] : null;
    }

    private static void PopulateModelFromSecret(SecretEditViewModel model, Secret secret)
    {
        if (secret is X509Secret x509Secret)
        {
            model.X509Source = x509Secret.Source;
            model.X509StoreLocation = x509Secret.StoreLocation.ToString();
            model.X509StoreName = x509Secret.StoreName.ToString();
            model.X509Thumbprint = x509Secret.Thumbprint;

            // The certificate is public, the private key is never returned to the view.
            model.X509CertificatePem = x509Secret.CertificatePem;
            model.X509HasPrivateKey = !string.IsNullOrEmpty(x509Secret.PrivateKeyPem);
        }
        // TextSecret: don't expose the value
        // RsaKeySecret: don't expose the private key
    }

    private static Secret CreateSecretFromModel(SecretEditViewModel model, Secret existingSecret)
    {
        return model.SecretType switch
        {
            nameof(TextSecret) => CreateTextSecret(model, existingSecret.Value as TextSecret),
            nameof(RsaKeySecret) => CreateRsaKeySecret(model, existingSecret.Value as RsaKeySecret),
            nameof(X509Secret) => CreateX509Secret(model, existingSecret.Value as X509Secret),
            _ => throw new InvalidOperationException($"Unknown secret type: {model.SecretType}"),
        };
    }

    private static TextSecret CreateTextSecret(SecretEditViewModel model, TextSecret existing)
    {
        var secret = existing ?? new TextSecret();
        if (!string.IsNullOrEmpty(model.TextValue))
        {
            secret.Text = model.TextValue;
        }
        return secret;
    }

    private static RsaKeySecret CreateRsaKeySecret(SecretEditViewModel model, RsaKeySecret existing)
    {
        if (existing != null)
        {
            // Keep existing keys, they can't be modified
            return existing;
        }

        // Generate new RSA key pair
        using var rsa = RSA.Create(model.RsaKeySize > 0 ? model.RsaKeySize : 2048);
        return new RsaKeySecret
        {
            PublicKey = Convert.ToBase64String(rsa.ExportRSAPublicKey()),
            PrivateKey = Convert.ToBase64String(rsa.ExportRSAPrivateKey()),
        };
    }

    private static X509Secret CreateX509Secret(SecretEditViewModel model, X509Secret existing)
    {
        if (model.X509Source == X509SecretSource.Pem)
        {
            var secret = X509Secret.FromPem(model.X509CertificatePem, model.X509PrivateKeyPem);

            // The private key is never displayed, so an empty value keeps the current one.
            if (secret.PrivateKeyPem is null && existing?.Source == X509SecretSource.Pem)
            {
                secret.PrivateKeyPem = existing.PrivateKeyPem;
            }

            return secret;
        }

        var storeLocation = Enum.TryParse<StoreLocation>(model.X509StoreLocation, out var loc) ? loc : StoreLocation.CurrentUser;
        var storeName = Enum.TryParse<StoreName>(model.X509StoreName, out var name) ? name : StoreName.My;

        return new X509Secret
        {
            StoreLocation = storeLocation,
            StoreName = storeName,
            Thumbprint = model.X509Thumbprint,
        };
    }

    private async Task SaveSecretAsync(string name, Secret secret, string store, SecretSaveOptions options)
    {
        if (!string.IsNullOrEmpty(store))
        {
            await _secretManager.SaveSecretAsync(name, secret, store, options);
        }
        else
        {
            await _secretManager.SaveSecretAsync(name, secret, options);
        }
    }

    private static RouteValueDictionary GetFilterRouteValues(SecretIndexOptions options)
    {
        var values = new RouteValueDictionary();

        if (!string.IsNullOrEmpty(options.Search))
        {
            values[OptionsSearch] = options.Search;
        }

        if (options.Status != SecretStatusFilter.All)
        {
            values[OptionsStatus] = options.Status.ToString();
        }

        if (!string.IsNullOrEmpty(options.Type))
        {
            values[OptionsType] = options.Type;
        }

        return values;
    }

    private static bool Contains(string value, string search)
        => value?.Contains(search, StringComparison.OrdinalIgnoreCase) == true;

    private static string GetSimpleTypeName(string fullTypeName)
    {
        if (string.IsNullOrEmpty(fullTypeName))
        {
            return nameof(TextSecret);
        }

        var lastDot = fullTypeName.LastIndexOf('.');
        return lastDot >= 0 ? fullTypeName[(lastDot + 1)..] : fullTypeName;
    }
}
