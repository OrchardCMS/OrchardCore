using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using OrchardCore.Admin;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Documents;
using OrchardCore.Entities;
using OrchardCore.Layers.Handlers;
using OrchardCore.Layers.Models;
using OrchardCore.Layers.Services;
using OrchardCore.Layers.ViewModels;
using OrchardCore.Rules;
using OrchardCore.Rules.Services;
using OrchardCore.Settings;
using YesSql;

namespace OrchardCore.Layers.Controllers;

[Admin("Layers/{action}/{id?}", "Layers.{action}")]
public sealed class AdminController : Controller
{
    private readonly IContentDefinitionManager _contentDefinitionManager;
    private readonly IContentManager _contentManager;
    private readonly IContentItemDisplayManager _contentItemDisplayManager;
    private readonly ISiteService _siteService;
    private readonly ILayerService _layerService;
    private readonly IAuthorizationService _authorizationService;
    private readonly ISession _session;
    private readonly IUpdateModelAccessor _updateModelAccessor;
    private readonly IVolatileDocumentManager<LayerState> _layerStateManager;
    private readonly IDisplayManager<Condition> _conditionDisplayManager;
    private readonly IDisplayManager<Rule> _ruleDisplayManager;
    private readonly IDisplayManager<LayerEditViewModel> _layerDisplayManager;
    private readonly IConditionIdGenerator _conditionIdGenerator;
    private readonly IEnumerable<IConditionFactory> _conditionFactories;
    private readonly INotifier _notifier;
    private readonly IShapeFactory _shapeFactory;
    private readonly ILogger _logger;

    internal readonly IStringLocalizer S;
    internal readonly IHtmlLocalizer H;

    public AdminController(
        IContentDefinitionManager contentDefinitionManager,
        IContentManager contentManager,
        IContentItemDisplayManager contentItemDisplayManager,
        ISiteService siteService,
        ILayerService layerService,
        IAuthorizationService authorizationService,
        ISession session,
        IUpdateModelAccessor updateModelAccessor,
        IVolatileDocumentManager<LayerState> layerStateManager,
        IDisplayManager<Condition> conditionDisplayManager,
        IDisplayManager<Rule> ruleDisplayManager,
        IDisplayManager<LayerEditViewModel> layerDisplayManager,
        IConditionIdGenerator conditionIdGenerator,
        IEnumerable<IConditionFactory> conditionFactories,
        IStringLocalizer<AdminController> stringLocalizer,
        IHtmlLocalizer<AdminController> htmlLocalizer,
        INotifier notifier,
        IShapeFactory shapeFactory,
        ILogger<AdminController> logger)
    {
        _contentDefinitionManager = contentDefinitionManager;
        _contentManager = contentManager;
        _contentItemDisplayManager = contentItemDisplayManager;
        _siteService = siteService;
        _layerService = layerService;
        _authorizationService = authorizationService;
        _session = session;
        _updateModelAccessor = updateModelAccessor;
        _layerStateManager = layerStateManager;
        _conditionDisplayManager = conditionDisplayManager;
        _ruleDisplayManager = ruleDisplayManager;
        _layerDisplayManager = layerDisplayManager;
        _conditionIdGenerator = conditionIdGenerator;
        _conditionFactories = conditionFactories;
        _notifier = notifier;
        _shapeFactory = shapeFactory;
        S = stringLocalizer;
        H = htmlLocalizer;
        _logger = logger;
    }

    [Admin("Layers", "Layers.Index")]
    public async Task<IActionResult> Index()
    {
        if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageLayers))
        {
            return Forbid();
        }

        var layers = await _layerService.GetLayersAsync();
        var widgets = await _layerService.GetLayerWidgetsMetadataAsync(c => c.Latest == true);

        var model = new LayersIndexViewModel { Layers = layers.Layers.ToList() };

        var contentDefinitions = await _contentDefinitionManager.ListTypeDefinitionsAsync();

        model.Zones = (await _siteService.GetSettingsAsync<LayerSettings>()).Zones ?? [];
        model.Widgets = [];

        foreach (var widget in widgets.OrderBy(x => x.Position))
        {
            var zone = widget.Zone;
            List<dynamic> list;
            if (!model.Widgets.TryGetValue(zone, out list))
            {
                model.Widgets.Add(zone, list = []);
            }

            if (contentDefinitions.Any(c => c.Name == widget.ContentItem.ContentType))
            {
                var widgetSummary = await _contentItemDisplayManager.BuildDisplayAsync(widget.ContentItem, _updateModelAccessor.ModelUpdater, OrchardCoreConstants.DisplayType.SummaryAdmin);

                if (widgetSummary.TryGetProperty<IShape>("Type", out var typeZone) &&
                    typeZone.Items.OfType<IShape>().FirstOrDefault(shape => shape.Metadata.Type == "ContentsType_SummaryAdmin") is { } typeShape)
                {
                    typeShape.Metadata.Alternates.Add("ContentsType_SummaryAdmin_NoLink");
                }

                widgetSummary.Properties["Checkbox"] = null;

                list.Add(widgetSummary);
            }
            else
            {
                _logger.LogWarning("The Widget content item with id {ContentItemId} has no matching {ContentType} content type definition.", widget.ContentItem.ContentItemId, widget.ContentItem.ContentType);
                await _notifier.WarningAsync(H["The Widget content item with id {0} has no matching {1} content type definition.", widget.ContentItem.ContentItemId, widget.ContentItem.ContentType]);
            }
        }

        // The AdminList shape renders the layers with the configured layout (List, Grid, ...), and places the button adding
        // a layer at the top of the list, like the buttons of the other admin lists.
        model.List = new AdminListContext<Layer>
        {
            Source = model.Layers,
            Actions = await _shapeFactory.CreateAsync("LayersCreateButton"),
        };

        return View(model);
    }

    public async Task<IActionResult> Create()
    {
        if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageLayers))
        {
            return Forbid();
        }

        var model = new LayerEditViewModel();

        model.Editor = await _layerDisplayManager.BuildEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: true);

        return View(model);
    }

    [HttpPost, ActionName("Create")]
    public async Task<IActionResult> CreatePost(LayerEditViewModel model)
    {
        if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageLayers))
        {
            return Forbid();
        }

        var layers = await _layerService.LoadLayersAsync();

        model.Editor = await _layerDisplayManager.UpdateEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: true);

        ValidateViewModel(model, layers, isNew: true);

        if (ModelState.IsValid)
        {
            var layer = new Layer
            {
                Name = model.Name,
                Description = model.Description,
                LayerRule = new Rule(),
            };

            _conditionIdGenerator.GenerateUniqueId(layer.LayerRule);

            layers.Layers.Add(layer);

            await _layerService.UpdateAsync(layers);

            return RedirectToAction(nameof(Edit), new { name = layer.Name, });
        }

        return View(model);
    }

    public async Task<IActionResult> Edit(string name)
    {
        if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageLayers))
        {
            return Forbid();
        }

        var layers = await _layerService.GetLayersAsync();

        var layer = layers.Layers.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.Ordinal));

        if (layer == null)
        {
            return NotFound();
        }

        var rule = await _ruleDisplayManager.BuildDisplayAsync(layer.LayerRule, _updateModelAccessor.ModelUpdater, OrchardCoreConstants.DisplayType.Summary);
        rule.Properties["ConditionId"] = layer.LayerRule.ConditionId;

        var thumbnails = new Dictionary<string, dynamic>();
        foreach (var factory in _conditionFactories)
        {
            var condition = factory.Create();
            var thumbnail = await _conditionDisplayManager.BuildDisplayAsync(condition, _updateModelAccessor.ModelUpdater, OrchardCoreConstants.DisplayType.Thumbnail);
            thumbnail.Properties["Condition"] = condition;
            thumbnail.Properties["TargetUrl"] = Url.ActionLink("Create", "LayerRule", new { name, type = factory.Name });
            thumbnails.Add(factory.Name, thumbnail);
        }

        var model = new LayerEditViewModel
        {
            Name = layer.Name,
            Description = layer.Description,
            LayerRule = rule,
            Thumbnails = thumbnails,
        };

        model.Editor = await _layerDisplayManager.BuildEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: false);

        return View(model);
    }

    [HttpPost, ActionName("Edit")]
    public async Task<IActionResult> EditPost(LayerEditViewModel model)
    {
        if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageLayers))
        {
            return Forbid();
        }

        var layers = await _layerService.LoadLayersAsync();

        model.Editor = await _layerDisplayManager.UpdateEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: false);

        ValidateViewModel(model, layers, isNew: false);

        if (ModelState.IsValid)
        {
            var layer = layers.Layers.FirstOrDefault(x => string.Equals(x.Name, model.Name, StringComparison.Ordinal));

            if (layer == null)
            {
                return NotFound();
            }

            layer.Name = model.Name;
            layer.Description = model.Description;

            await _layerService.UpdateAsync(layers);

            return RedirectToAction(nameof(Index));
        }

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(string name)
    {
        if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageLayers))
        {
            return Forbid();
        }

        var layers = await _layerService.LoadLayersAsync();

        var layer = layers.Layers.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.Ordinal));

        if (layer == null)
        {
            return NotFound();
        }

        var widgets = await _layerService.GetLayerWidgetsMetadataAsync(c => c.Latest == true);

        if (!widgets.Any(x => string.Equals(x.Layer, name, StringComparison.OrdinalIgnoreCase)))
        {
            layers.Layers.Remove(layer);
            await _layerService.UpdateAsync(layers);
            await _notifier.SuccessAsync(H["Layer deleted successfully."]);
        }
        else
        {
            await _notifier.ErrorAsync(H["The layer couldn't be deleted: you must remove any associated widgets first."]);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> UpdatePosition(string contentItemId, double position, string zone)
    {
        if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageLayers))
        {
            return Unauthorized();
        }

        // Load the latest version first if any
        var contentItem = await _contentManager.GetAsync(contentItemId, VersionOptions.Latest);

        if (contentItem == null)
        {
            return NotFound();
        }

        if (!contentItem.TryGet<LayerMetadata>(out var layerMetadata))
        {
            return Forbid();
        }

        layerMetadata.Position = position;
        layerMetadata.Zone = zone;

        contentItem.Apply(layerMetadata);

        await _session.SaveAsync(contentItem);

        // In case the moved contentItem is the draft for a published contentItem we update it's position too.
        // We do that because we want the position of published and draft version to be the same.
        if (contentItem.IsPublished() == false)
        {
            var publishedContentItem = await _contentManager.GetAsync(contentItemId, VersionOptions.Published);
            if (publishedContentItem != null)
            {
                if (!publishedContentItem.TryGet(out layerMetadata))
                {
                    return Forbid();
                }

                layerMetadata.Position = position;
                layerMetadata.Zone = zone;

                publishedContentItem.Apply(layerMetadata);

                await _session.SaveAsync(publishedContentItem);
            }
        }

        // The state will be updated once the ambient session is committed.
        await _layerStateManager.UpdateAsync(new LayerState());

        if (Request.Headers != null && Request.Headers.XRequestedWith == "XMLHttpRequest")
        {
            return Ok();
        }
        else
        {
            return RedirectToAction(nameof(Index));
        }
    }

    private void ValidateViewModel(LayerEditViewModel model, LayersDocument layers, bool isNew)
    {
        if (string.IsNullOrWhiteSpace(model.Name))
        {
            ModelState.AddModelError(nameof(LayerEditViewModel.Name), S["The layer name is required."]);
        }
        else if (isNew && layers.Layers.Any(x => string.Equals(x.Name, model.Name, StringComparison.OrdinalIgnoreCase)))
        {
            ModelState.AddModelError(nameof(LayerEditViewModel.Name), S["The layer name already exists."]);
        }
    }
}
