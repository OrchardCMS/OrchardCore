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
using OrchardCore.Localization;
using OrchardCore.Navigation;
using OrchardCore.Routing;
using OrchardCore.Sitemaps.Models;
using OrchardCore.Sitemaps.Services;
using OrchardCore.Sitemaps.ViewModels;

namespace OrchardCore.Sitemaps.Controllers;

[Admin("SitemapIndexes/{action}/{sitemapId?}", "SitemapIndexes{action}")]
public sealed class SitemapIndexController : Controller
{
    private readonly IStringLocalizerFactory _localizerFactory;

    private const string _optionsSearch = "Options.Search";

    private readonly ISitemapHelperService _sitemapService;
    private readonly IAuthorizationService _authorizationService;
    private readonly ISitemapIdGenerator _sitemapIdGenerator;
    private readonly ISitemapManager _sitemapManager;
    private readonly IDisplayManager<CreateSitemapIndexViewModel> _displayManager;
    private readonly PagerOptions _pagerOptions;
    private readonly IUpdateModelAccessor _updateModelAccessor;
    private readonly INotifier _notifier;
    private readonly IShapeFactory _shapeFactory;

    internal readonly IStringLocalizer S;
    internal readonly IHtmlLocalizer H;

    public SitemapIndexController(
        ISitemapHelperService sitemapService,
        IAuthorizationService authorizationService,
        ISitemapIdGenerator sitemapIdGenerator,
        ISitemapManager sitemapManager,
        IDisplayManager<CreateSitemapIndexViewModel> displayManager,
        IOptionsMonitor<PagerOptions> pagerOptions,
        IUpdateModelAccessor updateModelAccessor,
        IShapeFactory shapeFactory,
        IStringLocalizer<SitemapIndexController> stringLocalizer,
        IHtmlLocalizer<SitemapIndexController> htmlLocalizer,
        INotifier notifier,
        IStringLocalizerFactory localizerFactory)
    {
        _localizerFactory = localizerFactory;
        _sitemapService = sitemapService;
        _authorizationService = authorizationService;
        _sitemapIdGenerator = sitemapIdGenerator;
        _sitemapManager = sitemapManager;
        _displayManager = displayManager;
        _pagerOptions = pagerOptions.CurrentValue;
        _updateModelAccessor = updateModelAccessor;
        _notifier = notifier;
        _shapeFactory = shapeFactory;
        S = stringLocalizer;
        H = htmlLocalizer;
    }

    public async Task<IActionResult> List(
        ContentOptions options,
        PagerParameters pagerParameters)
    {
        if (!await _authorizationService.AuthorizeAsync(User, SitemapsPermissions.ManageSitemaps))
        {
            return Forbid();
        }

        var pager = new Pager(pagerParameters, _pagerOptions);

        var sitemaps = (await _sitemapManager.GetSitemapsAsync())
            .OfType<SitemapIndex>();

        if (!string.IsNullOrWhiteSpace(options.Search))
        {
            sitemaps = sitemaps.Where(x => x.Name.Contains(options.Search, StringComparison.OrdinalIgnoreCase));
        }

        var count = sitemaps.Count();

        var results = sitemaps
            .Skip(pager.GetStartIndex())
            .Take(pager.PageSize)
            .ToList();

        // Maintain previous route data when generating page links.
        var routeData = new RouteData();

        if (!string.IsNullOrEmpty(options.Search))
        {
            routeData.Values.TryAdd(_optionsSearch, options.Search);
        }

        var pagerShape = await _shapeFactory.PagerAsync(pager, count, routeData);

        var model = new ListSitemapIndexViewModel
        {
            SitemapIndexes = results.Select(sm => new SitemapIndexListEntry { SitemapId = sm.SitemapId, Name = sm.Name, Enabled = sm.Enabled }).ToList(),
            Options = options,
            Pager = pagerShape,
        };

        model.Options.ContentsBulkAction =
        [
            new SelectListItem(_localizerFactory.Localize(CommonLocalizationSources.Delete), nameof(ContentsBulkAction.Remove)),
        ];

        // The AdminList shape renders the rows with the configured layout (List, Grid, ...).
        model.List = new AdminListContext<SitemapIndexListEntry>
        {
            Source = model.SitemapIndexes,
            Pager = model.Pager,
        };

        return View(model);
    }

    [HttpPost, ActionName(nameof(List))]
    [FormValueRequired("submit.Filter")]
    public ActionResult ListFilterPOST(ListSitemapIndexViewModel model)
        => RedirectToAction(nameof(List), new RouteValueDictionary
        {
            { _optionsSearch, model.Options.Search },
        });

    public async Task<IActionResult> Create()
    {
        if (!await _authorizationService.AuthorizeAsync(User, SitemapsPermissions.ManageSitemaps))
        {
            return Forbid();
        }

        var sitemaps = await _sitemapManager.GetSitemapsAsync();

        var containableSitemaps = sitemaps
            .Where(s => s.GetType() != typeof(SitemapIndex))
            .Select(s => new ContainableSitemapEntryViewModel
            {
                SitemapId = s.SitemapId,
                Name = s.Name,
                IsChecked = false,
            })
            .OrderBy(s => s.Name)
            .ToArray();

        var model = new CreateSitemapIndexViewModel
        {
            ContainableSitemaps = containableSitemaps,
        };

        model.Editor = await _displayManager.BuildEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: true);

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateSitemapIndexViewModel model)
    {
        if (!await _authorizationService.AuthorizeAsync(User, SitemapsPermissions.ManageSitemaps))
        {
            return Forbid();
        }

        var sitemap = new SitemapIndex
        {
            SitemapId = _sitemapIdGenerator.GenerateUniqueId(),
        };

        var indexSource = new SitemapIndexSource
        {
            Id = _sitemapIdGenerator.GenerateUniqueId(),
        };

        sitemap.SitemapSources.Add(indexSource);

        model.Editor = await _displayManager.UpdateEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: true);

        ValidateName(model.Name);

        if (ModelState.IsValid)
        {
            await _sitemapService.ValidatePathAsync(model.Path, _updateModelAccessor.ModelUpdater);

        }

        // Path validation may invalidate model state.
        if (ModelState.IsValid)
        {
            sitemap.Name = model.Name;
            sitemap.Enabled = model.Enabled;
            sitemap.Path = model.Path;

            indexSource.ContainedSitemapIds = model.ContainableSitemaps
                .Where(m => m.IsChecked)
                .Select(m => m.SitemapId)
                .ToArray();

            await _sitemapManager.UpdateSitemapAsync(sitemap);

            await _notifier.SuccessAsync(H["Sitemap index created successfully."]);

            return RedirectToAction(nameof(List));
        }

        // If we got this far, something failed, redisplay form
        return View(model);
    }

    public async Task<IActionResult> Edit(string sitemapId)
    {
        if (!await _authorizationService.AuthorizeAsync(User, SitemapsPermissions.ManageSitemaps))
        {
            return Forbid();
        }

        var sitemap = (await _sitemapManager.GetSitemapAsync(sitemapId)) as SitemapIndex;

        if (sitemap == null)
        {
            return NotFound();
        }

        var sitemaps = await _sitemapManager.GetSitemapsAsync();

        var indexSource = sitemap.SitemapSources.FirstOrDefault() as SitemapIndexSource;

        var containableSitemaps = sitemaps
            .Where(s => s.GetType() != typeof(SitemapIndex))
            .Select(s => new ContainableSitemapEntryViewModel
            {
                SitemapId = s.SitemapId,
                Name = s.Name,
                IsChecked = indexSource.ContainedSitemapIds.Any(id => id == s.SitemapId),
            })
            .OrderBy(s => s.Name)
            .ToArray();

        var model = new EditSitemapIndexViewModel
        {
            SitemapId = sitemap.SitemapId,
            Name = sitemap.Name,
            Enabled = sitemap.Enabled,
            Path = sitemap.Path,
            SitemapIndexSource = indexSource,
            ContainableSitemaps = containableSitemaps,
        };

        model.Editor = await _displayManager.BuildEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: false);

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(EditSitemapIndexViewModel model)
    {
        if (!await _authorizationService.AuthorizeAsync(User, SitemapsPermissions.ManageSitemaps))
        {
            return Forbid();
        }

        var sitemap = await _sitemapManager.LoadSitemapAsync(model.SitemapId);

        if (sitemap == null)
        {
            return NotFound();
        }

        var indexSource = sitemap.SitemapSources.FirstOrDefault() as SitemapIndexSource;

        model.SitemapIndexSource = indexSource;

        model.Editor = await _displayManager.UpdateEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: false);

        // A sitemap that was named before the names were validated can still be edited without renaming it.
        if (!string.Equals(model.Name, sitemap.Name, StringComparison.Ordinal))
        {
            ValidateName(model.Name);
        }

        if (ModelState.IsValid)
        {
            await _sitemapService.ValidatePathAsync(model.Path, _updateModelAccessor.ModelUpdater, sitemap.SitemapId);
        }

        // Path validation may invalidate model state.
        if (ModelState.IsValid)
        {
            sitemap.Name = model.Name;
            sitemap.Enabled = model.Enabled;
            sitemap.Path = model.Path;

            indexSource.ContainedSitemapIds = model.ContainableSitemaps
                .Where(m => m.IsChecked)
                .Select(m => m.SitemapId)
                .ToArray();

            await _sitemapManager.UpdateSitemapAsync(sitemap);

            await _notifier.SuccessAsync(H["Sitemap index updated successfully."]);

            return RedirectToAction(nameof(List));
        }

        // If we got this far, something failed, redisplay form
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(string sitemapId)
    {
        if (!await _authorizationService.AuthorizeAsync(User, SitemapsPermissions.ManageSitemaps))
        {
            return Forbid();
        }

        var sitemap = await _sitemapManager.LoadSitemapAsync(sitemapId);

        if (sitemap == null)
        {
            return NotFound();
        }

        await _sitemapManager.DeleteSitemapAsync(sitemapId);

        await _notifier.SuccessAsync(H["Sitemap index deleted successfully."]);

        return RedirectToAction(nameof(List));
    }

    [HttpPost]
    public async Task<IActionResult> Toggle(string sitemapId)
    {
        if (!await _authorizationService.AuthorizeAsync(User, SitemapsPermissions.ManageSitemaps))
        {
            return Forbid();
        }

        var sitemap = await _sitemapManager.LoadSitemapAsync(sitemapId);

        if (sitemap == null)
        {
            return NotFound();
        }

        sitemap.Enabled = !sitemap.Enabled;

        await _sitemapManager.UpdateSitemapAsync(sitemap);

        await _notifier.SuccessAsync(H["Sitemap index menu toggled successfully."]);

        return RedirectToAction(nameof(List));
    }

    [HttpPost, ActionName("List")]
    [FormValueRequired("submit.BulkAction")]
    public async Task<ActionResult> ListPost(ViewModels.ContentOptions options, IEnumerable<string> itemIds)
    {
        if (!await _authorizationService.AuthorizeAsync(User, SitemapsPermissions.ManageSitemaps))
        {
            return Forbid();
        }

        if (itemIds?.Any() == true)
        {
            var sitemapsList = await _sitemapManager.LoadSitemapsAsync();
            var checkedContentItems = sitemapsList.Where(x => itemIds.Contains(x.SitemapId));
            switch (options.BulkAction)
            {
                case ContentsBulkAction.None:
                    break;
                case ContentsBulkAction.Remove:
                    foreach (var item in checkedContentItems)
                    {
                        await _sitemapManager.DeleteSitemapAsync(item.SitemapId);
                    }
                    await _notifier.SuccessAsync(H["Sitemap indices successfully removed."]);
                    break;
                default:
                    return BadRequest();
            }
        }

        return RedirectToAction(nameof(List));
    }

    private void ValidateName(string name)
    {
        if (!SitemapHelperService.IsValidName(name))
        {
            ModelState.AddModelError(nameof(SitemapType.Name), S["The name can't contain '..' or any of the following characters: {0}.", string.Join(' ', SitemapHelperService.InvalidCharactersForName)]);
        }
    }
}
