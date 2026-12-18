using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using OrchardCore.Admin;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Shapes;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Indexing.Core;
using OrchardCore.Indexing.Jobs;
using OrchardCore.Indexing.Models;
using OrchardCore.Indexing.ViewModels;
using OrchardCore.Infrastructure.Entities;
using OrchardCore.Jobs;
using OrchardCore.Jobs.Models;
using OrchardCore.Localization;
using OrchardCore.Modules;
using OrchardCore.Navigation;
using OrchardCore.Routing;

namespace OrchardCore.Indexing.Controllers;

public sealed class AdminController : Controller
{
    private readonly IStringLocalizerFactory _localizerFactory;

    private const string _optionsSearch = "Options.Search";

    private readonly IAuthorizationService _authorizationService;
    private readonly IUpdateModelAccessor _updateModelAccessor;
    private readonly IIndexProfileManager _indexProfileManager;
    private readonly IndexingOptions _indexingOptions;
    private readonly IDisplayManager<IndexProfile> _displayManager;
    private readonly IServiceProvider _serviceProvider;
    private readonly INotifier _notifier;
    private readonly IJobManager _jobManager;
    private readonly string _nodeId;

    internal readonly IHtmlLocalizer H;
    internal readonly IStringLocalizer S;

    public AdminController(
        IAuthorizationService authorizationService,
        IUpdateModelAccessor updateModelAccessor,
        IIndexProfileManager indexProfileManager,
        IDisplayManager<IndexProfile> displayManager,
        IOptions<IndexingOptions> indexingOptions,
        IServiceProvider serviceProvider,
        INotifier notifier,
        IJobManager jobManager,
        IOptions<NodeOptions> nodeOptions,
        IHtmlLocalizer<AdminController> htmlLocalizer,
        IStringLocalizer<AdminController> stringLocalizer,
        IStringLocalizerFactory localizerFactory)
    {
        _localizerFactory = localizerFactory;
        _authorizationService = authorizationService;
        _updateModelAccessor = updateModelAccessor;
        _indexProfileManager = indexProfileManager;
        _displayManager = displayManager;
        _serviceProvider = serviceProvider;
        _indexingOptions = indexingOptions.Value;
        _notifier = notifier;
        _jobManager = jobManager;
        _nodeId = nodeOptions.Value.Id;
        H = htmlLocalizer;
        S = stringLocalizer;
    }

    [Admin("indexing", "IndexingIndex")]
    public async Task<IActionResult> Index(
        IndexingEntityOptions options,
        PagerParameters pagerParameters,
        [FromServices] IOptions<PagerOptions> pagerOptions,
        [FromServices] IShapeFactory shapeFactory)
    {
        if (!await _authorizationService.AuthorizeAsync(User, IndexingPermissions.ManageIndexes))
        {
            return Forbid();
        }

        var pager = new Pager(pagerParameters, pagerOptions.Value);

        var result = await _indexProfileManager.PageAsync(pager.Page, pager.PageSize, new QueryContext
        {
            Sorted = true,
            Name = options.Search,
        });

        // Maintain previous route data when generating page links.
        var routeData = new RouteData();

        if (!string.IsNullOrEmpty(options.Search))
        {
            routeData.Values.TryAdd(_optionsSearch, options.Search);
        }

        var sourceGroups = _indexingOptions.Sources
            .Select(x => new
            {
                Source = x.Key,
                ProviderName = x.Value.ProviderName,
            })
            .OrderBy(x => x.ProviderName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.Source.Type)
            .GroupBy(x => x.ProviderName, StringComparer.OrdinalIgnoreCase)
            .Select(group => new IndexSourceGroupViewModel
            {
                ProviderName = group.Key,
                ProviderDisplayName = _indexingOptions.Providers.TryGetValue(group.Key, out var provider)
                    ? provider.DisplayName?.Value ?? group.Key
                    : group.Key,
                Sources = group.Select(x => x.Source).ToArray(),
            })
            .ToArray();

        var viewModel = new AdminIndexViewModel
        {
            Models = result.Models.ToList(),
            Options = options,
            Pager = await shapeFactory.PagerAsync(pager, result.Count, routeData),
            Sources = sourceGroups.SelectMany(x => x.Sources).ToArray(),
            SourceGroups = sourceGroups,
        };

        viewModel.Options.BulkActions =
        [
            new SelectListItem(S["Synchronize"], nameof(IndexingEntityAction.Synchronize)),
            new SelectListItem(S["Reset"], nameof(IndexingEntityAction.Reset)),
            new SelectListItem(S["Rebuild"], nameof(IndexingEntityAction.Rebuild)),
            new SelectListItem(_localizerFactory.Localize(CommonLocalizationSources.Delete), nameof(IndexingEntityAction.Remove)),
        ];

        // The AdminList shape renders the index profiles with the configured layout (List, Grid, ...).
        viewModel.List = new AdminListContext<IndexProfile>
        {
            Source = viewModel.Models,
            Pager = viewModel.Pager,
        };

        return View(viewModel);
    }

    [HttpPost]
    [ActionName(nameof(Index))]
    [FormValueRequired("submit.Filter")]
    [Admin("indexing", "IndexingIndex")]
    public ActionResult IndexFilterPost(ListEntitiesViewModel model)
    {
        return RedirectToAction(nameof(Index), new RouteValueDictionary
        {
            { _optionsSearch, model.Options?.Search },
        });
    }

    [Admin("indexing/create/{providerName}/{type}", "IndexingCreate")]
    public async Task<ActionResult> Create(string providerName, string type)
    {
        if (!await _authorizationService.AuthorizeAsync(User, IndexingPermissions.ManageIndexes))
        {
            return Forbid();
        }

        if (!_indexingOptions.Sources.TryGetValue(new IndexProfileKey(providerName, type), out var service))
        {
            await _notifier.ErrorAsync(H["Unable to find a provider named '{0}' with the type '{1}'.", providerName, type]);

            return RedirectToAction(nameof(Index));
        }

        var indexProfile = await _indexProfileManager.NewAsync(providerName, type);

        if (indexProfile == null)
        {
            await _notifier.ErrorAsync(H["Invalid provider or type."]);

            return RedirectToAction(nameof(Index));
        }

        var model = new ModelViewModel
        {
            DisplayName = service.DisplayName,
            Editor = await _displayManager.BuildEditorAsync(indexProfile, _updateModelAccessor.ModelUpdater, isNew: true),
        };

        return View(model);
    }

    [HttpPost]
    [ActionName(nameof(Create))]
    [Admin("indexing/create/{providerName}/{type}", "IndexingCreate")]
    public async Task<ActionResult> CreatePost(string providerName, string type)
    {
        if (!await _authorizationService.AuthorizeAsync(User, IndexingPermissions.ManageIndexes))
        {
            return Forbid();
        }

        if (!_indexingOptions.Sources.TryGetValue(new IndexProfileKey(providerName, type), out var service))
        {
            await _notifier.ErrorAsync(H["Unable to find a provider with the name '{0}'.", providerName]);

            return RedirectToAction(nameof(Index));
        }

        var indexProfile = await _indexProfileManager.NewAsync(providerName, type);

        if (indexProfile == null)
        {
            await _notifier.ErrorAsync(H["Invalid provider or type."]);

            return RedirectToAction(nameof(Index));
        }

        var model = new ModelViewModel
        {
            DisplayName = service.DisplayName,
            Editor = await _displayManager.UpdateEditorAsync(indexProfile, _updateModelAccessor.ModelUpdater, isNew: true),
        };

        var validate = await _indexProfileManager.ValidateAsync(indexProfile);

        if (!validate.Succeeded && ModelState.IsValid)
        {
            foreach (var error in validate.Errors)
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

        if (ModelState.IsValid)
        {
            var indexManager = _serviceProvider.GetKeyedService<IIndexManager>(indexProfile.ProviderName);

            if (indexManager is null)
            {
                await _notifier.ErrorAsync(H["No index manager found to rebuild index for provider '{0}'.", indexProfile.ProviderName]);

                return RedirectToAction(nameof(Index));
            }

            // Before creating the index in the provider, we need to create it locally to ensure all the properties are set.
            await _indexProfileManager.CreateAsync(indexProfile);

            if (!await indexManager.CreateAsync(indexProfile))
            {
                // Delete the index locally if we failed to create it in the provider.
                await _indexProfileManager.DeleteAsync(indexProfile);

                await _notifier.ErrorAsync(H["Unable to create the index for the provider '{0}'.", indexProfile.ProviderName]);

                return View(model);
            }

            await QueueSynchronizeAsync(indexProfile);

            await _notifier.SuccessAsync(H["An index has been created successfully. The synchronizing process was triggered in the background."]);

            return RedirectToAction(nameof(Index));
        }

        return View(model);
    }

    [Admin("indexing/edit/{id}", "IndexingEdit")]
    public async Task<ActionResult> Edit(string id)
    {
        if (!await _authorizationService.AuthorizeAsync(User, IndexingPermissions.ManageIndexes))
        {
            return Forbid();
        }

        var indexProfile = await _indexProfileManager.FindByIdAsync(id);

        if (indexProfile == null)
        {
            return NotFound();
        }

        var model = new ModelViewModel
        {
            DisplayName = indexProfile.Name,
            Editor = await _displayManager.BuildEditorAsync(indexProfile, _updateModelAccessor.ModelUpdater, isNew: false),
        };

        return View(model);
    }

    [HttpPost]
    [ActionName(nameof(Edit))]
    [Admin("indexing/edit/{id}", "IndexingEdit")]
    public async Task<ActionResult> EditPost(string id)
    {
        if (!await _authorizationService.AuthorizeAsync(User, IndexingPermissions.ManageIndexes))
        {
            return Forbid();
        }

        var indexProfile = await _indexProfileManager.FindByIdAsync(id);

        if (indexProfile == null)
        {
            return NotFound();
        }

        var model = new ModelViewModel
        {
            DisplayName = indexProfile.Name,
            Editor = await _displayManager.UpdateEditorAsync(indexProfile, _updateModelAccessor.ModelUpdater, isNew: false),
        };

        var validate = await _indexProfileManager.ValidateAsync(indexProfile);

        if (!validate.Succeeded && ModelState.IsValid)
        {
            foreach (var error in validate.Errors)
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

        if (ModelState.IsValid)
        {
            await _indexProfileManager.UpdateAsync(indexProfile);

            await _notifier.SuccessAsync(H["An index has been updated successfully."]);

            return RedirectToAction(nameof(Index));
        }

        return View(model);
    }

    [HttpPost]
    [Admin("indexing/delete/{id}", "IndexingDelete")]
    public async Task<IActionResult> Delete(string id, bool force = false)
    {
        if (!await _authorizationService.AuthorizeAsync(User, IndexingPermissions.ManageIndexes))
        {
            return Forbid();
        }

        var indexProfile = await _indexProfileManager.FindByIdAsync(id);

        if (indexProfile == null)
        {
            return NotFound();
        }

        var indexManager = _serviceProvider.GetKeyedService<IIndexManager>(indexProfile.ProviderName);

        if (force)
        {
            await indexManager?.DeleteAsync(indexProfile);
            await _indexProfileManager.DeleteAsync(indexProfile);

            await _notifier.SuccessAsync(H["The index was removed successfully."]);

            return RedirectToAction(nameof(Index));
        }

        if (indexManager is null)
        {
            await _notifier.ErrorAsync(H["No index manager found to rebuild index for provider '{0}'.", indexProfile.ProviderName]);

            return RedirectToAction(nameof(Index));
        }

        var exists = await indexManager.ExistsAsync(indexProfile.IndexFullName);

        if (exists && !await indexManager.DeleteAsync(indexProfile))
        {
            await _notifier.ErrorAsync(H["Unable to delete the index for the provider {0}.", indexProfile.ProviderName]);

            return RedirectToAction(nameof(Index));
        }

        if (await _indexProfileManager.DeleteAsync(indexProfile))
        {
            await _notifier.SuccessAsync(H["The index was removed successfully."]);
        }
        else
        {
            await _notifier.ErrorAsync(H["Unable to delete the index locally. Try force-deleting the index."]);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Admin("indexing/reset/{id}", "IndexingReset")]
    public async Task<IActionResult> Reset(string id)
    {
        if (!await _authorizationService.AuthorizeAsync(User, IndexingPermissions.ManageIndexes))
        {
            return Forbid();
        }

        var indexProfile = await _indexProfileManager.FindByIdAsync(id);

        if (indexProfile == null)
        {
            return NotFound();
        }

        await _indexProfileManager.ResetAsync(indexProfile);
        await _indexProfileManager.UpdateAsync(indexProfile);
        await QueueSynchronizeAsync(indexProfile);

        await _notifier.SuccessAsync(H["An index has been reset successfully. The synchronizing process was triggered in the background."]);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Admin("indexing/synchronize/{id}", "IndexingSynchronize")]
    public async Task<IActionResult> Synchronize(string id)
    {
        if (!await _authorizationService.AuthorizeAsync(User, IndexingPermissions.ManageIndexes))
        {
            return Forbid();
        }

        var indexProfile = await _indexProfileManager.FindByIdAsync(id);

        if (indexProfile == null)
        {
            return NotFound();
        }

        await QueueSynchronizeAsync(indexProfile);

        await _notifier.SuccessAsync(H["The synchronizing process was triggered in the background."]);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Admin("indexing/rebuild/{id}", "IndexingRebuild")]
    public async Task<IActionResult> Rebuild(string id)
    {
        if (!await _authorizationService.AuthorizeAsync(User, IndexingPermissions.ManageIndexes))
        {
            return Forbid();
        }

        var indexProfile = await _indexProfileManager.FindByIdAsync(id);

        if (indexProfile == null)
        {
            return NotFound();
        }

        var indexManager = _serviceProvider.GetKeyedService<IIndexManager>(indexProfile.ProviderName);

        if (indexManager is null)
        {
            await _notifier.ErrorAsync(H["No index manager found to rebuild index for provider '{0}'.", indexProfile.ProviderName]);

            return RedirectToAction(nameof(Index));
        }

        await _indexProfileManager.ResetAsync(indexProfile);
        await _indexProfileManager.UpdateAsync(indexProfile);

        if (await indexManager.RebuildAsync(indexProfile))
        {
            await QueueSynchronizeAsync(indexProfile);

            await _notifier.SuccessAsync(H["An index has been rebuilt successfully. The synchronizing process was triggered in the background."]);
        }
        else
        {
            await _notifier.ErrorAsync(H["An error occurred while rebuilding the index."]);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ActionName(nameof(Index))]
    [FormValueRequired("submit.BulkAction")]
    [Admin("indexing", "IndexingIndex")]
    public async Task<ActionResult> IndexPost(IndexingEntityOptions options, IEnumerable<string> itemIds)
    {
        if (!await _authorizationService.AuthorizeAsync(User, IndexingPermissions.ManageIndexes))
        {
            return Forbid();
        }

        if (itemIds?.Any() == true)
        {
            var indexManagers = new Dictionary<string, IIndexManager>();

            switch (options.BulkAction)
            {
                case IndexingEntityAction.None:
                    break;
                case IndexingEntityAction.Remove:
                    var removeCounter = 0;
                    foreach (var id in itemIds)
                    {
                        var indexProfile = await _indexProfileManager.FindByIdAsync(id);

                        if (indexProfile == null)
                        {
                            continue;
                        }

                        if (!indexManagers.TryGetValue(indexProfile.ProviderName, out var indexManager))
                        {
                            indexManager = _serviceProvider.GetKeyedService<IIndexManager>(indexProfile.ProviderName);
                            indexManagers.Add(indexProfile.ProviderName, indexManager);
                        }

                        if (indexManager is null)
                        {
                            continue;
                        }

                        var exists = await indexManager.ExistsAsync(indexProfile.IndexFullName);

                        if (exists && !await indexManager.DeleteAsync(indexProfile))
                        {
                            continue;
                        }

                        if (await _indexProfileManager.DeleteAsync(indexProfile))
                        {
                            removeCounter++;
                        }
                    }

                    if (removeCounter == 0)
                    {
                        await _notifier.WarningAsync(H["No indexes were removed."]);
                    }
                    else
                    {
                        await _notifier.SuccessAsync(H.Plural(removeCounter, "1 index has been removed successfully.", "{0} indexes have been removed successfully."));
                    }
                    break;

                case IndexingEntityAction.Reset:
                    var resetCounter = 0;

                    foreach (var id in itemIds)
                    {
                        var indexProfile = await _indexProfileManager.FindByIdAsync(id);

                        if (indexProfile == null)
                        {
                            continue;
                        }

                        await _indexProfileManager.ResetAsync(indexProfile);
                        await _indexProfileManager.UpdateAsync(indexProfile);
                        await QueueSynchronizeAsync(indexProfile);

                        resetCounter++;
                    }

                    if (resetCounter == 0)
                    {
                        await _notifier.WarningAsync(H["No indexes were reset."]);
                    }
                    else
                    {
                        await _notifier.SuccessAsync(H.Plural(resetCounter, "1 index has been reset successfully.", "{0} indexes have been reset successfully."));
                    }
                    break;

                case IndexingEntityAction.Synchronize:
                    var synchronizedCounter = 0;

                    foreach (var id in itemIds)
                    {
                        var index = await _indexProfileManager.FindByIdAsync(id);

                        if (index == null)
                        {
                            continue;
                        }

                        await QueueSynchronizeAsync(index);

                        synchronizedCounter++;
                    }

                    if (synchronizedCounter == 0)
                    {
                        await _notifier.WarningAsync(H["No indexes were synchronized."]);
                    }
                    else
                    {
                        await _notifier.SuccessAsync(H.Plural(synchronizedCounter, "1 index has been synchronized successfully.", "{0} indexes have been synchronized successfully."));
                    }
                    break;
                case IndexingEntityAction.Rebuild:
                    var rebuildCounter = 0;
                    foreach (var id in itemIds)
                    {
                        var indexProfile = await _indexProfileManager.FindByIdAsync(id);

                        if (indexProfile == null)
                        {
                            continue;
                        }

                        if (!indexManagers.TryGetValue(indexProfile.ProviderName, out var indexManager))
                        {
                            indexManager = _serviceProvider.GetKeyedService<IIndexManager>(indexProfile.ProviderName);
                            indexManagers.Add(indexProfile.ProviderName, indexManager);
                        }

                        if (indexManager is null)
                        {
                            continue;
                        }

                        if (!await indexManager.RebuildAsync(indexProfile))
                        {
                            continue;
                        }

                        rebuildCounter++;

                        await _indexProfileManager.ResetAsync(indexProfile);
                        await _indexProfileManager.UpdateAsync(indexProfile);
                        await QueueSynchronizeAsync(indexProfile);
                    }

                    if (rebuildCounter == 0)
                    {
                        await _notifier.WarningAsync(H["No indexes were rebuilt."]);
                    }
                    else
                    {
                        await _notifier.SuccessAsync(H.Plural(rebuildCounter, "1 index has been rebuilt successfully.", "{0} indexes have been rebuilt successfully."));
                    }
                    break;
                default:
                    return BadRequest();
            }
        }

        return RedirectToAction(nameof(Index));
    }

    // Queues the synchronization of an index as a job, so that it is recorded with its outcome, and two
    // synchronizations of the same index never run at once. It runs on this server when the index of its provider is
    // kept by each server.
    private Task<JobRun> QueueSynchronizeAsync(IndexProfile indexProfile)
    {
        var isLocal = _indexingOptions.IsLocalProvider(indexProfile.ProviderName);

        return _jobManager.EnqueueAsync<IndexProfileSynchronizeJob>(new IndexProfileSynchronizeJobParameters { IndexProfileId = indexProfile.Id }, request =>
        {
            request.Title = indexProfile.Name;
            request.Trigger = JobTriggers.Manual;
            request.CorrelationId = indexProfile.Id;
            request.RequireCurrentNode = isLocal;

            // The index was just reset, rebuilt or asked to be synchronized: the synchronizations of the index that
            // didn't end are obsolete, and are replaced by this one, which starts once they ended. Each server
            // synchronizes its own copy of an index it keeps for itself.
            request.ConcurrencyKey = isLocal ? $"{IndexProfileSynchronizeJob.Name}:{indexProfile.Id}:{_nodeId}" : $"{IndexProfileSynchronizeJob.Name}:{indexProfile.Id}";
            request.CancelInProgress = true;
        });
    }
}
