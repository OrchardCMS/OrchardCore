using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using OrchardCore.Admin;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.DisplayManagement.Shapes;
using OrchardCore.Environment.Shell;
using OrchardCore.Localization;
using OrchardCore.Routing;
using OrchardCore.UrlRewriting.Endpoints.Rules;
using OrchardCore.UrlRewriting.Models;
using OrchardCore.UrlRewriting.ViewModels;

namespace OrchardCore.UrlRewriting.Controllers;

[Admin("UrlRewriting/{action}/{id?}", "UrlRewriting{action}")]
public sealed class AdminController : Controller
{
    private readonly IStringLocalizerFactory _localizerFactory;

    private readonly IAuthorizationService _authorizationService;
    private readonly INotifier _notifier;
    private readonly IDisplayManager<RewriteRule> _rewriteRuleDisplayManager;
    private readonly IUpdateModelAccessor _updateModelAccessor;
    private readonly IServiceProvider _serviceProvider;
    private readonly IShellReleaseManager _shellReleaseManager;
    private readonly IRewriteRulesManager _rewriteRulesManager;
    private readonly UrlRewriteRuleSourceOptions _ruleSourceOptions;

    internal readonly IStringLocalizer S;
    internal readonly IHtmlLocalizer H;

    public AdminController(
        IDisplayManager<RewriteRule> rewriteRuleDisplayManager,
        IAuthorizationService authorizationService,
        INotifier notifier,
        IShellReleaseManager shellReleaseManager,
        IRewriteRulesManager rewriteRulesManager,
        IUpdateModelAccessor updateModelAccessor,
        IServiceProvider serviceProvider,
        IOptions<UrlRewriteRuleSourceOptions> ruleSourceOptions,
        IStringLocalizer<AdminController> stringLocalizer,
        IHtmlLocalizer<AdminController> htmlLocalizer
        ,
        IStringLocalizerFactory localizerFactory)
    {
        _localizerFactory = localizerFactory;
        _rewriteRuleDisplayManager = rewriteRuleDisplayManager;
        _authorizationService = authorizationService;
        _notifier = notifier;
        _shellReleaseManager = shellReleaseManager;
        _rewriteRulesManager = rewriteRulesManager;
        _updateModelAccessor = updateModelAccessor;
        _serviceProvider = serviceProvider;
        _ruleSourceOptions = ruleSourceOptions.Value;
        S = stringLocalizer;
        H = htmlLocalizer;
    }

    public async Task<IActionResult> Index(
        RewriteRuleOptions options)
    {
        if (!await _authorizationService.AuthorizeAsync(User, UrlRewritingPermissions.ManageUrlRewritingRules))
        {
            return Forbid();
        }

        var rules = await _rewriteRulesManager.GetAllAsync();

        var model = new ListRewriteRuleViewModel
        {
            Rules = rules.ToList(),
            Options = options,
            SourceNames = _ruleSourceOptions.Sources.Keys,
        };

        model.Options.BulkActions =
        [
            new SelectListItem(_localizerFactory.Localize(CommonLocalizationSources.Delete), nameof(RewriteRuleAction.Remove)),
        ];

        // The AdminList shape renders the rules with the configured layout (List, Grid, ...).
        model.List = new AdminListContext<RewriteRule>
        {
            Source = model.Rules,
        };

        return View(model);
    }

    public async Task<ActionResult> Create(string id)
    {
        if (!await _authorizationService.AuthorizeAsync(User, UrlRewritingPermissions.ManageUrlRewritingRules))
        {
            return Forbid();
        }

        var ruleSource = _serviceProvider.GetKeyedRewriteRuleSource(id);

        if (ruleSource == null)
        {
            await _notifier.ErrorAsync(H["Unable to find a rule-source that can handle the source '{0}'.", id]);

            return RedirectToAction(nameof(Index));
        }

        var rule = await _rewriteRulesManager.NewAsync(id);

        if (rule == null)
        {
            await _notifier.ErrorAsync(H["Invalid rule source."]);

            return RedirectToAction(nameof(Index));
        }

        var model = new RewriteRuleViewModel
        {
            DisplayName = GetSourceDisplayName(id),
            Editor = await _rewriteRuleDisplayManager.BuildEditorAsync(rule, _updateModelAccessor.ModelUpdater, isNew: true),
        };

        return View(model);
    }

    [HttpPost]
    [ActionName(nameof(Create))]
    public async Task<ActionResult> CreatePOST(string id)
    {
        if (!await _authorizationService.AuthorizeAsync(User, UrlRewritingPermissions.ManageUrlRewritingRules))
        {
            return Forbid();
        }

        var ruleSource = _serviceProvider.GetKeyedRewriteRuleSource(id);

        if (ruleSource == null)
        {
            await _notifier.ErrorAsync(H["Unable to find a rule-source that can handle the source '{0}'.", id]);

            return RedirectToAction(nameof(Index));
        }

        var rule = await _rewriteRulesManager.NewAsync(id);

        if (rule == null)
        {
            await _notifier.ErrorAsync(H["Invalid rule source."]);

            return RedirectToAction(nameof(Index));
        }

        var model = new RewriteRuleViewModel
        {
            DisplayName = GetSourceDisplayName(id),
            Editor = await _rewriteRuleDisplayManager.UpdateEditorAsync(rule, _updateModelAccessor.ModelUpdater, isNew: true),
        };

        await ValidateRuleAsync(rule);
        if (ModelState.IsValid)
        {
            await _rewriteRulesManager.SaveAsync(rule);

            await _notifier.SuccessAsync(H["Rule created successfully."]);

            return RedirectToAction(nameof(Index));
        }

        _shellReleaseManager.SuspendReleaseRequest();

        return View(model);
    }

    public async Task<ActionResult> Edit(string id)
    {
        if (!await _authorizationService.AuthorizeAsync(User, UrlRewritingPermissions.ManageUrlRewritingRules))
        {
            return Forbid();
        }

        var rule = await _rewriteRulesManager.FindByIdAsync(id);

        if (rule == null)
        {
            return NotFound();
        }

        var model = new RewriteRuleViewModel
        {
            DisplayName = rule.Name,
            Editor = await _rewriteRuleDisplayManager.BuildEditorAsync(rule, _updateModelAccessor.ModelUpdater, isNew: false),
        };

        return View(model);
    }

    [HttpPost]
    [ActionName(nameof(Edit))]
    public async Task<ActionResult> EditPOST(string id)
    {
        if (!await _authorizationService.AuthorizeAsync(User, UrlRewritingPermissions.ManageUrlRewritingRules))
        {
            return Forbid();
        }

        var rule = await _rewriteRulesManager.FindByIdAsync(id);

        if (rule == null)
        {
            return NotFound();
        }

        // Clone the rule to prevent modifying the original instance in the store.
        var ruleToUpdate = rule.Clone();

        var model = new RewriteRuleViewModel
        {
            DisplayName = ruleToUpdate.Name,
            Editor = await _rewriteRuleDisplayManager.UpdateEditorAsync(ruleToUpdate, _updateModelAccessor.ModelUpdater, isNew: false),
        };

        await ValidateRuleAsync(ruleToUpdate);
        if (ModelState.IsValid)
        {
            await _rewriteRulesManager.SaveAsync(ruleToUpdate);

            await _notifier.SuccessAsync(H["Rule updated successfully."]);

            return RedirectToAction(nameof(Index));
        }

        _shellReleaseManager.SuspendReleaseRequest();

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(string id)
    {
        if (!await _authorizationService.AuthorizeAsync(User, UrlRewritingPermissions.ManageUrlRewritingRules))
        {
            return Forbid();
        }

        var rule = await _rewriteRulesManager.FindByIdAsync(id);

        if (rule == null)
        {
            return NotFound();
        }

        await _rewriteRulesManager.DeleteAsync(rule);

        await _notifier.SuccessAsync(H["Rule deleted successfully."]);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ActionName(nameof(Index))]
    [FormValueRequired("submit.BulkAction")]
    public async Task<ActionResult> IndexPost(RewriteRuleOptions options, IEnumerable<string> ruleIds)
    {
        if (!await _authorizationService.AuthorizeAsync(User, UrlRewritingPermissions.ManageUrlRewritingRules))
        {
            return Forbid();
        }

        if (ruleIds?.Any() == true)
        {
            switch (options.BulkAction)
            {
                case RewriteRuleAction.None:
                    break;
                case RewriteRuleAction.Remove:
                    foreach (var id in ruleIds)
                    {
                        var rule = await _rewriteRulesManager.FindByIdAsync(id);

                        if (rule == null)
                        {
                            continue;
                        }

                        await _rewriteRulesManager.DeleteAsync(rule);
                    }
                    await _notifier.SuccessAsync(H["Rules removed successfully."]);
                    break;
                default:
                    return BadRequest();
            }
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateRuleAsync(RewriteRule rule)
    {
        var result = await _rewriteRulesManager.ValidateAsync(rule);
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.ErrorMessage);
        }
        if (!result.Succeeded && result.Errors.Count == 0)
        {
            ModelState.AddModelError(string.Empty, S["The rule is invalid."]);
        }
    }

    private string GetSourceDisplayName(string sourceName)
    {
        // A source registered in the service collection without 'AddRewriteRuleSource' isn't described.
        return _ruleSourceOptions.Sources.TryGetValue(sourceName, out var descriptor)
            ? _localizerFactory.Localize(descriptor.DisplayName).Value
            : sourceName;
    }
}
