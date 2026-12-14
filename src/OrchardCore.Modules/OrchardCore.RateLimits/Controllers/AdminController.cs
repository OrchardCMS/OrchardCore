using OrchardCore.Localization;
using System.Globalization;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using OrchardCore.Admin;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Environment.Shell;
using OrchardCore.Infrastructure.Entities;
using OrchardCore.Localization;
using OrchardCore.Navigation;
using OrchardCore.RateLimits.Core;
using OrchardCore.RateLimits.Models;
using OrchardCore.RateLimits.Services;
using OrchardCore.RateLimits.ViewModels;
using OrchardCore.Routing;

namespace OrchardCore.RateLimits.Controllers;

[Admin("RateLimits/{action}/{policyId?}", "RateLimits.{action}")]
public sealed class AdminController : Controller
{
    private readonly IStringLocalizerFactory _localizerFactory;

    private const string PublishedPolicyLimiterMessage = "This policy is enabled and cannot be modified. To modify it, disable it first or create another policy.";
    private const string DefaultClonedPolicyName = "Policy";
    private static readonly Regex s_indexedNameRegex = new(@"^(.*?)(?:\s*\((\d+)\))$", RegexOptions.Compiled);

    private static readonly string[] s_rateLimiterSourceNames =
    [
        FixedWindowRateLimiterSource.SourceName,
        SlidingWindowRateLimiterSource.SourceName,
        ConcurrencyRateLimiterSource.SourceName,
        TokenBucketRateLimiterSource.SourceName,
    ];

    private readonly IAuthorizationService _authorizationService;
    private readonly INotifier _notifier;
    private readonly IRateLimitPolicyStore _policyStore;
    private readonly IShellReleaseManager _shellReleaseManager;
    private readonly RateLimitsOptions _rateLimitsOptions;
    private readonly RateLimiterSourceOptions _limiterSourceOptions;
    private readonly IStringLocalizerFactory _stringLocalizerFactory;
    private readonly EndpointDataSource _endpointDataSource;
    private readonly IDisplayManager<RateLimitLimiter> _displayManager;
    private readonly IDisplayManager<RateLimitPolicyEditViewModel> _policyDisplayManager;
    private readonly IUpdateModelAccessor _updateModelAccessor;

    internal readonly IStringLocalizer S;
    internal readonly IHtmlLocalizer H;

    public AdminController(
        IAuthorizationService authorizationService,
        IDisplayManager<RateLimitLimiter> displayManager,
        IDisplayManager<RateLimitPolicyEditViewModel> policyDisplayManager,
        IUpdateModelAccessor updateModelAccessor,
        INotifier notifier,
        IRateLimitPolicyStore policyStore,
        IShellReleaseManager shellReleaseManager,
        EndpointDataSource endpointDataSource,
        IOptions<RateLimitsOptions> rateLimitsOptions,
        IOptions<RateLimiterSourceOptions> limiterSourceOptions,
        IStringLocalizerFactory stringLocalizerFactory,
        IStringLocalizer<AdminController> stringLocalizer,
        IHtmlLocalizer<AdminController> htmlLocalizer,
        IStringLocalizerFactory localizerFactory)
    {
        _localizerFactory = localizerFactory;
        _authorizationService = authorizationService;
        _displayManager = displayManager;
        _policyDisplayManager = policyDisplayManager;
        _updateModelAccessor = updateModelAccessor;
        _notifier = notifier;
        _policyStore = policyStore;
        _shellReleaseManager = shellReleaseManager;
        _endpointDataSource = endpointDataSource;
        _rateLimitsOptions = rateLimitsOptions.Value;
        _limiterSourceOptions = limiterSourceOptions.Value;
        _stringLocalizerFactory = stringLocalizerFactory;
        S = stringLocalizer;
        H = htmlLocalizer;
    }

    [Admin("RateLimits", "RateLimits.Index")]
    public async Task<IActionResult> Index(
        string searchText = null,
        PagerParameters pagerParameters = null,
        [FromServices] IOptions<PagerOptions> pagerOptions = null,
        [FromServices] IShapeFactory shapeFactory = null)
    {
        if (!await _authorizationService.AuthorizeAsync(User, RateLimitsPermissions.ManageRateLimits))
        {
            return Forbid();
        }

        IEnumerable<RateLimitPolicy> policies = await GetCurrentPoliciesAsync();

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            policies = policies.Where(x => SearchMatches(x, searchText));
        }

        var pager = new Pager(pagerParameters, pagerOptions.Value);
        var orderedPolicies = policies
            .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var totalCount = orderedPolicies.Length;
        var pagedPolicies = orderedPolicies
            .Skip(pager.GetStartIndex())
            .Take(pager.PageSize)
            .ToArray();

        RouteData routeData = null;

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            routeData = new RouteData();
            routeData.Values[nameof(searchText)] = searchText;
        }

        var model = new RateLimitsIndexViewModel
        {
            Policies = pagedPolicies,
            SearchText = searchText,
            BuiltInRouteLimits = BuildBuiltInRouteLimits(),
            BuiltInGroupLimits = BuildBuiltInGroupLimits(),
            BulkActions =
            [
                new SelectListItem(S["Enable"], nameof(RateLimitPolicyBulkAction.Enable)),
                new SelectListItem(S["Disable"], nameof(RateLimitPolicyBulkAction.Disable)),
                new SelectListItem(_localizerFactory.Localize(CommonLocalizationSources.Delete), nameof(RateLimitPolicyBulkAction.Remove)),
            ],
            Pager = totalCount > pager.PageSize
                ? await shapeFactory.PagerAsync(pager, totalCount, routeData)
                : null,
        };

        // Each bulk action carries its own warning about the website restarting, so the list uses the
        // module's own toolbar rather than the generic AdminListToolbar.
        var toolbar = await shapeFactory.CreateAsync("RateLimitsToolbar", Arguments.From(new
        {
            ItemsCount = pagedPolicies.Length,
            BulkActions = model.BulkActions,
        }));

        // The AdminList shape renders the policies with the configured layout (List, Grid, ...).
        model.List = new AdminListContext<RateLimitPolicy>
        {
            Source = model.Policies,
            Toolbar = toolbar,
            Pager = model.Pager,
        };

        return View(model);
    }

    public async Task<IActionResult> Create()
    {
        if (!await _authorizationService.AuthorizeAsync(User, RateLimitsPermissions.ManageRateLimits))
        {
            return Forbid();
        }

        var model = CreateEditViewModel();

        model.Editor = await _policyDisplayManager.BuildEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: true);

        return View(model);
    }

    [HttpPost]
    [ActionName(nameof(Create))]
    public async Task<IActionResult> CreatePost(RateLimitPolicyEditViewModel model)
    {
        if (!await _authorizationService.AuthorizeAsync(User, RateLimitsPermissions.ManageRateLimits))
        {
            return Forbid();
        }

        // The editor lists the policy types and the groups, and is displayed again when the policy is invalid.
        model.PolicyScopes = CreatePolicyScopeList();
        model.LimiterSources = BuildLimiterSources();
        model.AvailableGroups = BuildAvailableGroupList(model.GroupName);
        model.AreLimiterChangesAllowed = true;
        model.PublishedPolicyLimiterMessage = S[PublishedPolicyLimiterMessage];
        model.InitialIsEnabled = false;
        model.EnabledUtc = null;

        model.Editor = await _policyDisplayManager.UpdateEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: true);

        ValidatePolicy(model, null, existingPolicy: null, await GetCurrentPoliciesAsync());

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var policy = ToPolicy(model);
        policy.PolicyId = IdGenerator.GenerateId();
        policy.EnabledUtc = model.IsEnabled ? DateTime.UtcNow : null;

        await _policyStore.CreateAsync(policy);

        if (ShouldReloadPolicy(wasEnabled: false, isEnabled: policy.IsEnabled))
        {
            _shellReleaseManager.RequestRelease();
        }

        await _notifier.SuccessAsync(H["Policy created successfully."]);

        return RedirectToAction(nameof(Edit), new { policyId = policy.PolicyId });
    }

    public async Task<IActionResult> Edit(string policyId)
    {
        if (!await _authorizationService.AuthorizeAsync(User, RateLimitsPermissions.ManageRateLimits))
        {
            return Forbid();
        }

        var policy = await GetCurrentPolicyAsync(policyId);
        if (policy is null)
        {
            return NotFound();
        }

        var model = await CreateEditViewModelAsync(policy);

        model.Editor = await _policyDisplayManager.BuildEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: false);

        return View(model);
    }

    [HttpPost]
    [ActionName(nameof(Edit))]
    public async Task<IActionResult> EditPost(string policyId, RateLimitPolicyEditViewModel model)
        => await SavePolicyAsync(policyId, model);

    [HttpPost]
    public async Task<IActionResult> Enable(string policyId)
    {
        if (!await _authorizationService.AuthorizeAsync(User, RateLimitsPermissions.ManageRateLimits))
        {
            return Forbid();
        }

        var policy = await GetCurrentPolicyAsync(policyId);
        if (policy is null)
        {
            return NotFound();
        }

        if (!policy.IsEnabled && !await _policyStore.SetStatusAsync(policyId, true))
        {
            return NotFound();
        }

        if (!policy.IsEnabled)
        {
            _shellReleaseManager.RequestRelease();
        }

        await _notifier.SuccessAsync(H["Policy enabled successfully."]);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Disable(string policyId)
    {
        if (!await _authorizationService.AuthorizeAsync(User, RateLimitsPermissions.ManageRateLimits))
        {
            return Forbid();
        }

        var policy = await GetCurrentPolicyAsync(policyId);
        if (policy is null)
        {
            return NotFound();
        }

        if (policy.IsEnabled && !await _policyStore.SetStatusAsync(policyId, false))
        {
            return NotFound();
        }

        if (policy.IsEnabled)
        {
            _shellReleaseManager.RequestRelease();
        }

        await _notifier.SuccessAsync(H["Policy disabled successfully."]);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(string policyId)
    {
        if (!await _authorizationService.AuthorizeAsync(User, RateLimitsPermissions.ManageRateLimits))
        {
            return Forbid();
        }

        var policy = await GetCurrentPolicyAsync(policyId);
        if (policy is null)
        {
            return NotFound();
        }

        await _policyStore.DeleteAsync(policy);

        if (policy.IsEnabled)
        {
            _shellReleaseManager.RequestRelease();
        }

        await _notifier.SuccessAsync(H["Policy deleted successfully."]);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Clone(string policyId)
    {
        if (!await _authorizationService.AuthorizeAsync(User, RateLimitsPermissions.ManageRateLimits))
        {
            return Forbid();
        }

        var policy = await GetCurrentPolicyAsync(policyId);
        if (policy is null)
        {
            return NotFound();
        }

        var clonedPolicy = CreateClonedPolicy(policy, await GetCurrentPoliciesAsync());
        await _policyStore.CreateAsync(clonedPolicy);
        await _notifier.SuccessAsync(H["Policy cloned successfully."]);

        return RedirectToAction(nameof(Edit), new { policyId = clonedPolicy.PolicyId });
    }

    [HttpPost]
    [FormValueRequired("submit.BulkAction")]
    [ActionName(nameof(Index))]
    public async Task<IActionResult> IndexPost(RateLimitsIndexViewModel model, IEnumerable<string> policyIds)
    {
        if (!await _authorizationService.AuthorizeAsync(User, RateLimitsPermissions.ManageRateLimits))
        {
            return Forbid();
        }

        var ids = policyIds?.Where(static id => !string.IsNullOrWhiteSpace(id)).ToArray() ?? [];

        if (ids.Length == 0)
        {
            return RedirectToAction(nameof(Index));
        }

        var policies = (await GetCurrentPoliciesAsync())
            .Where(x => ids.Contains(x.PolicyId, StringComparer.Ordinal))
            .ToArray();

        switch (model.BulkAction)
        {
            case RateLimitPolicyBulkAction.Enable:
                {
                    var totalChanged = 0;

                    foreach (var policy in policies.Where(x => !x.IsEnabled))
                    {
                        if (await _policyStore.SetStatusAsync(policy.PolicyId, true))
                        {
                            totalChanged++;
                        }
                    }

                    if (totalChanged == 0)
                    {
                        await _notifier.WarningAsync(H["No policies were enabled."]);
                        break;
                    }

                    _shellReleaseManager.RequestRelease();
                    await _notifier.SuccessAsync(H.Plural(totalChanged, "{1} policy was enabled successfully.", "{1} policies were enabled successfully.", totalChanged));

                    break;
                }

            case RateLimitPolicyBulkAction.Disable:
                {
                    var totalChanged = 0;

                    foreach (var policy in policies.Where(x => x.IsEnabled))
                    {
                        if (await _policyStore.SetStatusAsync(policy.PolicyId, false))
                        {
                            totalChanged++;
                        }
                    }

                    if (totalChanged == 0)
                    {
                        await _notifier.WarningAsync(H["No policies were disabled."]);
                        break;
                    }

                    _shellReleaseManager.RequestRelease();
                    await _notifier.SuccessAsync(H.Plural(totalChanged, "{1} policy was disabled successfully.", "{1} policies were disabled successfully.", totalChanged));

                    break;
                }

            case RateLimitPolicyBulkAction.Remove:
                {
                    var totalDeleted = 0;
                    var shouldReload = false;

                    foreach (var policy in policies)
                    {
                        if (await _policyStore.DeleteAsync(policy))
                        {
                            totalDeleted++;
                            shouldReload |= policy.IsEnabled;
                        }
                    }

                    if (totalDeleted == 0)
                    {
                        await _notifier.WarningAsync(H["No policies were deleted."]);
                        break;
                    }

                    if (shouldReload)
                    {
                        _shellReleaseManager.RequestRelease();
                    }

                    await _notifier.SuccessAsync(H.Plural(totalDeleted, "{1} policy was deleted successfully.", "{1} policies were deleted successfully.", totalDeleted));

                    break;
                }

            default:
                return BadRequest();
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<RateLimitPolicyEditViewModel> CreateEditViewModelAsync(RateLimitPolicy policy)
    {
        var model = CreateEditViewModel(policy.GroupName);
        model.PolicyId = policy.PolicyId;
        model.Policy = policy;
        model.Name = policy.Name;
        model.Description = policy.Description;
        model.Scope = policy.Scope;
        model.Path = policy.Path;
        model.GroupName = policy.GroupName;
        model.IsEnabled = policy.IsEnabled;
        model.InitialIsEnabled = policy.IsEnabled;
        model.AreLimiterChangesAllowed = AreLimiterChangesAllowed(policy);
        model.Status = policy.Status;
        model.EnabledUtc = policy.EnabledUtc;

        foreach (var limiter in policy.Limiters)
        {
            var shape = await _displayManager.BuildDisplayAsync(limiter, updater: null, displayType: OrchardCoreConstants.DisplayType.SummaryAdmin);
            ApplyLimiterShapeState(shape, policy.PolicyId, model.AreLimiterChangesAllowed, model.PublishedPolicyLimiterMessage);
            model.Limiters.Add(new ModelEntry<RateLimitLimiter>
            {
                Model = limiter,
                Shape = shape,
            });
        }

        return model;
    }

    private async Task<IActionResult> SavePolicyAsync(string policyId, RateLimitPolicyEditViewModel model)
    {
        if (!await _authorizationService.AuthorizeAsync(User, RateLimitsPermissions.ManageRateLimits))
        {
            return Forbid();
        }

        var existingPolicy = await GetCurrentPolicyAsync(policyId);
        if (existingPolicy is null)
        {
            return NotFound();
        }

        model.Editor = await _policyDisplayManager.UpdateEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: false);

        ValidatePolicy(model, policyId, existingPolicy, await GetCurrentPoliciesAsync());

        if (!ModelState.IsValid)
        {
            var invalidModel = await CreateEditViewModelAsync(existingPolicy);
            invalidModel.Name = model.Name;
            invalidModel.Description = model.Description;
            invalidModel.Scope = existingPolicy.IsEnabled ? existingPolicy.Scope : model.Scope;
            invalidModel.Path = existingPolicy.IsEnabled ? existingPolicy.Path : model.Path;
            invalidModel.GroupName = existingPolicy.IsEnabled ? existingPolicy.GroupName : model.GroupName;
            invalidModel.IsEnabled = existingPolicy.IsEnabled;
            invalidModel.Status = RateLimitPolicyStore.GetStatus(existingPolicy.IsEnabled);
            invalidModel.EnabledUtc = existingPolicy.EnabledUtc;

            // The policy is displayed again from its stored state, with the posted values kept by the model state.
            invalidModel.Editor = await _policyDisplayManager.BuildEditorAsync(invalidModel, _updateModelAccessor.ModelUpdater, isNew: false);

            return View("Edit", invalidModel);
        }

        var updated = ToPolicy(model, existingPolicy);
        updated.PolicyId = policyId;
        updated.Status = RateLimitPolicyStore.GetStatus(updated.IsEnabled);
        updated.EnabledUtc = updated.IsEnabled
            ? existingPolicy.IsEnabled ? existingPolicy.EnabledUtc ?? DateTime.UtcNow : DateTime.UtcNow
            : null;
        updated.Limiters.AddRange(existingPolicy.Limiters);

        await _policyStore.UpdateAsync(updated);

        if (ShouldReloadPolicy(existingPolicy.IsEnabled, updated.IsEnabled))
        {
            _shellReleaseManager.RequestRelease();
        }

        await _notifier.SuccessAsync(H["Policy saved successfully."]);

        return RedirectToAction(nameof(Index));
    }

    private RateLimitPolicy CreateClonedPolicy(RateLimitPolicy sourcePolicy, IReadOnlyCollection<RateLimitPolicy> policies)
    {
        var clonedPolicy = RateLimitPolicyStore.Clone(sourcePolicy);
        clonedPolicy.PolicyId = IdGenerator.GenerateId();
        clonedPolicy.Name = GenerateUniqueCloneName(sourcePolicy.Name, policies);
        clonedPolicy.IsEnabled = false;
        clonedPolicy.EnabledUtc = null;
        clonedPolicy.Status = RateLimitPolicyStore.GetStatus(clonedPolicy.IsEnabled);
        clonedPolicy.OwnerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        clonedPolicy.Author = User.Identity?.Name;

        return clonedPolicy;
    }

    private RateLimitPolicyEditViewModel CreateEditViewModel(string selectedGroup = null)
    {
        return new()
        {
            PolicyScopes = CreatePolicyScopeList(),
            AvailableGroups = BuildAvailableGroupList(selectedGroup),
            LimiterSources = BuildLimiterSources(),
            AreLimiterChangesAllowed = true,
            PublishedPolicyLimiterMessage = S[PublishedPolicyLimiterMessage],
        };
    }

    private void ValidatePolicy(RateLimitPolicyEditViewModel model, string currentPolicyId, RateLimitPolicy existingPolicy, IEnumerable<RateLimitPolicy> policies)
    {
        var effectiveScope = existingPolicy?.IsEnabled == true ? existingPolicy.Scope : model.Scope;
        var effectivePath = existingPolicy?.IsEnabled == true ? existingPolicy.Path : model.Path;
        var effectiveGroupName = existingPolicy?.IsEnabled == true ? existingPolicy.GroupName : model.GroupName;

        if (string.IsNullOrWhiteSpace(model.Name))
        {
            ModelState.AddModelError(nameof(model.Name), S["The policy name is required."]);
        }
        else if (policies.Any(x =>
            !string.Equals(x.PolicyId, currentPolicyId, StringComparison.Ordinal) &&
            string.Equals(x.Name, model.Name, StringComparison.OrdinalIgnoreCase)))
        {
            ModelState.AddModelError(nameof(model.Name), S["A policy with the same name already exists."]);
        }

        if (effectiveScope != RateLimitPolicyScope.Global &&
            effectiveScope != RateLimitPolicyScope.Endpoint &&
            effectiveScope != RateLimitPolicyScope.Group)
        {
            ModelState.AddModelError(nameof(model.Scope), S["The selected policy type is invalid."]);
        }

        if (effectiveScope == RateLimitPolicyScope.Endpoint)
        {
            if (string.IsNullOrWhiteSpace(effectivePath))
            {
                ModelState.AddModelError(nameof(model.Path), S["A request path is required for endpoint policies."]);
            }
            else if (!effectivePath.StartsWith('/'))
            {
                ModelState.AddModelError(nameof(model.Path), S["The request path must start with '/'."]);
            }
        }

        if (effectiveScope == RateLimitPolicyScope.Group && string.IsNullOrWhiteSpace(effectiveGroupName))
        {
            ModelState.AddModelError(nameof(model.GroupName), S["A rate-limit group is required for group policies."]);
        }
    }

    private RateLimitPolicy ToPolicy(RateLimitPolicyEditViewModel model, RateLimitPolicy existingPolicy = null)
    {
        var keepTargetConfiguration = existingPolicy?.IsEnabled ?? false;

        return new()
        {
            PolicyId = existingPolicy?.PolicyId,
            Name = model.Name?.Trim(),
            Description = model.Description?.Trim(),
            OwnerId = existingPolicy?.OwnerId ?? User.FindFirstValue(ClaimTypes.NameIdentifier),
            Author = existingPolicy?.Author ?? User.Identity?.Name,
            Scope = keepTargetConfiguration ? existingPolicy.Scope : model.Scope,
            Path = keepTargetConfiguration
                ? existingPolicy.Path
                : model.Scope == RateLimitPolicyScope.Endpoint ? model.Path?.Trim() : null,
            GroupName = keepTargetConfiguration
                ? existingPolicy.GroupName
                : model.Scope == RateLimitPolicyScope.Group ? model.GroupName?.Trim() : null,
            IsEnabled = existingPolicy?.IsEnabled ?? false,
            EnabledUtc = existingPolicy?.EnabledUtc,
        };
    }

    private IList<SelectListItem> CreatePolicyScopeList()
    {
        return
        [
            new SelectListItem(S["Global"], nameof(RateLimitPolicyScope.Global)),
            new SelectListItem(S["Endpoint"], nameof(RateLimitPolicyScope.Endpoint)),
            new SelectListItem(S["Group"], nameof(RateLimitPolicyScope.Group)),
        ];
    }

    private List<SelectListItem> BuildAvailableGroupList(string selectedGroup = null)
    {
        var groups = _endpointDataSource.Endpoints
            .SelectMany(GetRateLimitGroups)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(static groupName => groupName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (!string.IsNullOrWhiteSpace(selectedGroup) &&
            !groups.Contains(selectedGroup, StringComparer.OrdinalIgnoreCase))
        {
            groups.Add(selectedGroup);
            groups = [.. groups.OrderBy(static groupName => groupName, StringComparer.OrdinalIgnoreCase)];
        }

        var items = new List<SelectListItem>
        {
            new(S["Select a group"], string.Empty),
        };

        items.AddRange(groups.Select(groupName => new SelectListItem(groupName, groupName)));

        return items;
    }

    private List<RateLimiterSourceViewModel> BuildLimiterSources()
    {
        return
        [
            .. s_rateLimiterSourceNames
                .Where(sourceName => _limiterSourceOptions.Sources.ContainsKey(sourceName))
                .Select(sourceName => new RateLimiterSourceViewModel
                {
                    Name = sourceName,
                    DisplayName = _stringLocalizerFactory.Localize(_limiterSourceOptions.Sources[sourceName].DisplayName).Value,
                    Description = _stringLocalizerFactory.Localize(_limiterSourceOptions.Sources[sourceName].Description).Value,
                    DocumentationUrl = GetLimiterDocumentationUrl(sourceName),
                })
                .OrderBy(x => x.DisplayName, StringComparer.OrdinalIgnoreCase),
        ];
    }

    private List<BuiltInRouteRateLimitViewModel> BuildBuiltInRouteLimits()
    {
        var endpointsByName = _endpointDataSource.Endpoints
            .OfType<RouteEndpoint>()
            .ToLookup(
                static endpoint => endpoint.Metadata.GetMetadata<IRouteNameMetadata>()?.RouteName
                    ?? endpoint.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName,
                StringComparer.OrdinalIgnoreCase);

        return _rateLimitsOptions.RouteRateLimits
            .OrderBy(x => x.RouteName, StringComparer.OrdinalIgnoreCase)
            .Select(x => new BuiltInRouteRateLimitViewModel
            {
                Path = FormatPath(FindMatchingEndpoint(endpointsByName[x.RouteName], x.HttpMethods))
                    ?? x.RouteName,
                Methods = x.HttpMethods.Count == 0 ? [S["Any"]] : [.. x.HttpMethods],
            }).ToList();
    }

    private List<BuiltInGroupRateLimitViewModel> BuildBuiltInGroupLimits()
    {
        return
        [
            .. _rateLimitsOptions.GroupRateLimits
                .GroupBy(static x => x.GroupName, StringComparer.OrdinalIgnoreCase)
                .OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase)
                .Select(x => new BuiltInGroupRateLimitViewModel
                {
                    GroupName = x.Key,
                    LimiterCount = x.Count(),
                }),
        ];
    }

    private static RouteEndpoint FindMatchingEndpoint(IEnumerable<RouteEndpoint> endpoints, IReadOnlyList<string> methods)
    {
        foreach (var endpoint in endpoints)
        {
            var endpointMethods = endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods?
                .Where(static method => !string.IsNullOrWhiteSpace(method))
                .ToArray() ?? [];

            if (endpointMethods.Length == 0 && methods.Count == 0)
            {
                return endpoint;
            }

            if (endpointMethods.Length == methods.Count &&
                endpointMethods.All(method => methods.Contains(method, StringComparer.OrdinalIgnoreCase)))
            {
                return endpoint;
            }
        }

        return endpoints.FirstOrDefault();
    }

    private static string FormatPath(RouteEndpoint endpoint)
    {
        if (endpoint is null)
        {
            return null;
        }

        var path = endpoint.RoutePattern.RawText;
        if (string.IsNullOrWhiteSpace(path))
        {
            path = string.Concat(endpoint.RoutePattern.PathSegments.Select(FormatSegment));
        }

        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        return path.StartsWith('/') ? path : "/" + path;
    }

    private static string FormatSegment(RoutePatternPathSegment segment)
        => "/" + string.Concat(segment.Parts.Select(FormatPart));

    private static string FormatPart(RoutePatternPart part)
    {
        return part switch
        {
            RoutePatternLiteralPart literal => literal.Content,
            RoutePatternSeparatorPart separator => separator.Content,
            RoutePatternParameterPart parameter => "{" + parameter.Name + "}",
            _ => part.ToString(),
        };
    }

    private async Task<List<RateLimitPolicy>> GetCurrentPoliciesAsync()
        => [.. await _policyStore.GetAllAsync(PolicyVersion.Current)];

    private async Task<RateLimitPolicy> GetCurrentPolicyAsync(string policyId)
        => await _policyStore.FindByIdAsync(policyId, PolicyVersion.Current);

    private static bool SearchMatches(RateLimitPolicy policy, string searchText)
    {
        return Contains(policy.Name, searchText)
            || Contains(policy.Description, searchText)
            || Contains(policy.Path, searchText)
            || Contains(policy.GroupName, searchText);
    }

    private static bool Contains(string value, string searchText)
    {
        return !string.IsNullOrWhiteSpace(value) &&
            value.Contains(searchText, StringComparison.OrdinalIgnoreCase);
    }

    private static bool ShouldReloadPolicy(bool wasEnabled, bool isEnabled)
        => wasEnabled != isEnabled;

    private static string GenerateUniqueCloneName(string sourceName, IReadOnlyCollection<RateLimitPolicy> policies)
    {
        var existingNames = policies
            .Where(static policy => !string.IsNullOrWhiteSpace(policy.Name))
            .Select(static policy => policy.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var candidate = GetNextCloneName(sourceName);

        while (existingNames.Contains(candidate))
        {
            candidate = GetNextCloneName(candidate);
        }

        return candidate;
    }

    private static string GetNextCloneName(string name)
    {
        var trimmedName = string.IsNullOrWhiteSpace(name)
            ? DefaultClonedPolicyName
            : name.Trim();

        var match = s_indexedNameRegex.Match(trimmedName);
        if (match.Success && int.TryParse(match.Groups[2].Value, out var number))
        {
            var prefix = match.Groups[1].Value.TrimEnd();
            return $"{prefix} ({number + 1})";
        }

        return $"{trimmedName} (1)";
    }

    private static IEnumerable<string> GetRateLimitGroups(Endpoint endpoint)
        => endpoint?.Metadata
            .OfType<IRateLimitGroupMetadata>()
            .SelectMany(static metadata => metadata.GroupNames)
            .Where(static groupName => !string.IsNullOrWhiteSpace(groupName))
            .Distinct(StringComparer.OrdinalIgnoreCase)
        ?? [];

    private static bool AreLimiterChangesAllowed(RateLimitPolicy policy)
        => !(policy?.IsEnabled ?? false);

    private static string GetLimiterDocumentationUrl(string sourceName)
    {
        var fragment = sourceName switch
        {
            FixedWindowRateLimiterSource.SourceName => "#fixed-window",
            SlidingWindowRateLimiterSource.SourceName => "#sliding-window",
            ConcurrencyRateLimiterSource.SourceName => "#concurrency",
            TokenBucketRateLimiterSource.SourceName => "#token-bucket",
            _ => string.Empty,
        };

        return $"{Constants.DocsUrl}reference/modules/RateLimits/{fragment}";
    }

    private static void ApplyLimiterShapeState(IShape shape, string policyId, bool areLimiterChangesAllowed, string publishedPolicyLimiterMessage)
    {
        if (shape is null)
        {
            return;
        }

        var visited = new HashSet<IShape>();
        ApplyLimiterShapeState(shape, policyId, areLimiterChangesAllowed, publishedPolicyLimiterMessage, visited);
    }

    private static void ApplyLimiterShapeState(IShape shape, string policyId, bool areLimiterChangesAllowed, string publishedPolicyLimiterMessage, ISet<IShape> visited)
    {
        if (shape is null || !visited.Add(shape))
        {
            return;
        }

        shape.Properties["PolicyId"] = policyId;
        shape.Properties["CanManage"] = true;
        shape.Properties["AreLimiterChangesAllowed"] = areLimiterChangesAllowed;
        shape.Properties["PublishedPolicyLimiterMessage"] = publishedPolicyLimiterMessage;

        foreach (var childShape in shape.Properties.Values.OfType<IShape>())
        {
            ApplyLimiterShapeState(childShape, policyId, areLimiterChangesAllowed, publishedPolicyLimiterMessage, visited);
        }

        foreach (var childShape in shape.Items.OfType<IShape>())
        {
            ApplyLimiterShapeState(childShape, policyId, areLimiterChangesAllowed, publishedPolicyLimiterMessage, visited);
        }
    }
}
