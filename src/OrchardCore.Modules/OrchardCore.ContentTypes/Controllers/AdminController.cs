using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using OrchardCore.Admin;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.ContentManagement.Utilities;
using OrchardCore.Contents;
using OrchardCore.ContentTypes.Editors;
using OrchardCore.ContentTypes.Models;
using OrchardCore.DisplayManagement;
using OrchardCore.ContentTypes.ViewModels;
using OrchardCore.Data.Documents;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Routing;

namespace OrchardCore.ContentTypes.Controllers;

public sealed class AdminController : Controller
{
    private const string ListName = "ContentTypes";

    private readonly IContentDefinitionService _contentDefinitionService;
    private readonly IContentDefinitionManager _contentDefinitionManager;
    private readonly IAuthorizationService _authorizationService;
    private readonly IDocumentStore _documentStore;
    private readonly IContentDefinitionDisplayManager _contentDefinitionDisplayManager;
    private readonly INotifier _notifier;
    private readonly IUpdateModelAccessor _updateModelAccessor;
    private readonly IDisplayManager<CreateTypeViewModel> _createTypeDisplayManager;
    private readonly IDisplayManager<CreatePartViewModel> _createPartDisplayManager;
    private readonly IDisplayManager<AddFieldViewModel> _addFieldDisplayManager;
    private readonly IDisplayManager<AddPartsViewModel> _addPartsDisplayManager;
    private readonly IDisplayManager<AddReusablePartViewModel> _addReusablePartDisplayManager;
    private readonly IShapeFactory _shapeFactory;
    private readonly ContentTypesCookieOptions _cookieOptions;
    private readonly IEnumerable<Type> _contentPartTypes;
    private readonly IEnumerable<Type> _contentFieldTypes;

    internal readonly IHtmlLocalizer H;
    internal readonly IStringLocalizer S;

    public AdminController(
        IContentDefinitionDisplayManager contentDefinitionDisplayManager,
        IContentDefinitionService contentDefinitionService,
        IContentDefinitionManager contentDefinitionManager,
        IAuthorizationService authorizationService,
        IDocumentStore documentStore,
        IOptions<ContentOptions> contentOptions,
        IHtmlLocalizer<AdminController> htmlLocalizer,
        IStringLocalizer<AdminController> stringLocalizer,
        INotifier notifier,
        IUpdateModelAccessor updateModelAccessor,
        IDisplayManager<CreateTypeViewModel> createTypeDisplayManager,
        IDisplayManager<CreatePartViewModel> createPartDisplayManager,
        IDisplayManager<AddFieldViewModel> addFieldDisplayManager,
        IDisplayManager<AddPartsViewModel> addPartsDisplayManager,
        IDisplayManager<AddReusablePartViewModel> addReusablePartDisplayManager,
        IShapeFactory shapeFactory,
        IOptions<ContentTypesCookieOptions> cookieOptions)
    {
        _notifier = notifier;
        _contentDefinitionDisplayManager = contentDefinitionDisplayManager;
        _documentStore = documentStore;
        _authorizationService = authorizationService;
        _contentDefinitionService = contentDefinitionService;
        _contentDefinitionManager = contentDefinitionManager;
        _updateModelAccessor = updateModelAccessor;
        _createTypeDisplayManager = createTypeDisplayManager;
        _createPartDisplayManager = createPartDisplayManager;
        _addFieldDisplayManager = addFieldDisplayManager;
        _addPartsDisplayManager = addPartsDisplayManager;
        _addReusablePartDisplayManager = addReusablePartDisplayManager;
        _shapeFactory = shapeFactory;
        _cookieOptions = cookieOptions.Value;
        _contentPartTypes = contentOptions.Value.ContentPartOptions.Select(cpo => cpo.Type);
        _contentFieldTypes = contentOptions.Value.ContentFieldOptions.Select(cfo => cfo.Type);

        H = htmlLocalizer;
        S = stringLocalizer;
    }

    public Task<ActionResult> Index()
    {
        return List(groupByCategory: null);
    }

    #region Types

    [Admin("ContentTypes/List", "ListContentTypes")]
    public async Task<ActionResult> List(bool? groupByCategory)
    {
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.ViewContentTypes))
        {
            return Forbid();
        }

        var model = new ListContentTypesViewModel
        {
            Types = await GetTypesAsync(),
        };

        var entries = model.Types.Select(type => new ContentTypeEntry { Name = type.Name, DisplayName = type.DisplayName, TypeDefinition = type.TypeDefinition }).ToArray();

        var isGrouped = IsGroupedByCategory(groupByCategory);
        var grouping = await _shapeFactory.CreateAsync("ContentTypesListGrouping", Arguments.From(new
        {
            GroupByCategory = isGrouped,
        }));

        if (!isGrouped || entries.Length == 0)
        {
            // The AdminList shape renders the types with the configured layout (List, Grid, ...).
            model.List = new AdminListContext<ContentTypeEntry>
            {
                Source = entries,
                ToolbarActions = grouping,
            };

            return View("List", model);
        }

        // The categories share one toolbar and one layout, so the page renders them once, above its lists.
        model.Toolbar = await _shapeFactory.CreateAsync(AdminListConstants.ToolbarShapeType, Arguments.From(new
        {
            ListName,
            ItemsCount = entries.Length,
            ShowSelectAll = false,
            Actions = grouping,
        }));

        model.LayoutSelector = await _shapeFactory.CreateAsync(AdminListConstants.LayoutSelectorShapeType, Arguments.From(new
        {
            ListName,
        }));

        // The types without a category come last.
        var groups = entries
            .GroupBy(entry => entry.TypeDefinition.GetSettings<ContentTypeSettings>().Category?.Trim() ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .OrderBy(group => group.Key.Length == 0)
            .ThenBy(group => group.Key, StringComparer.OrdinalIgnoreCase);

        foreach (var group in groups)
        {
            model.Groups.Add(new AdminListContext<ContentTypeEntry>
            {
                Source = group.ToArray(),
                ShowLayoutSelector = false,
                Toolbar = await _shapeFactory.CreateAsync("ContentTypesGroupHeader", Arguments.From(new
                {
                    Category = group.Key,
                })),
            });
        }

        return View("List", model);
    }

    // The choice of the user is remembered in a cookie, like the layout of the admin lists.
    private bool IsGroupedByCategory(bool? groupByCategory)
    {
        if (groupByCategory is null)
        {
            return Request.Cookies.ContainsKey(_cookieOptions.ListGrouping);
        }

        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Secure = Request.IsHttps,
            Path = "/",
        };

        if (groupByCategory.Value)
        {
            cookieOptions.Expires = DateTimeOffset.UtcNow.AddYears(1);
            Response.Cookies.Append(_cookieOptions.ListGrouping, "category", cookieOptions);
        }
        else
        {
            Response.Cookies.Delete(_cookieOptions.ListGrouping, cookieOptions);
        }

        return groupByCategory.Value;
    }

    [Admin("ContentTypes/Create", "CreateType")]
    public async Task<ActionResult> Create(string suggestion)
    {
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.EditContentTypes))
        {
            return Forbid();
        }

        var viewModel = new CreateTypeViewModel { DisplayName = suggestion, Name = suggestion.ToSafeName() };

        viewModel.Editor = await _createTypeDisplayManager.BuildEditorAsync(viewModel, _updateModelAccessor.ModelUpdater, isNew: true);

        return View(viewModel);
    }

    [HttpPost, ActionName("Create")]
    public async Task<ActionResult> CreatePOST(CreateTypeViewModel viewModel)
    {
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.EditContentTypes))
        {
            return Forbid();
        }

        viewModel.Editor = await _createTypeDisplayManager.UpdateEditorAsync(viewModel, _updateModelAccessor.ModelUpdater, isNew: true);

        viewModel.DisplayName = viewModel.DisplayName?.Trim() ?? string.Empty;
        viewModel.Name ??= string.Empty;

        if (string.IsNullOrWhiteSpace(viewModel.DisplayName))
        {
            ModelState.AddModelError("DisplayName", S["The display name can't be empty."]);
        }
        var types = await LoadTypesAsync();

        if (types.Any(t => string.Equals(t.DisplayName.Trim(), viewModel.DisplayName.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            ModelState.AddModelError("DisplayName", S["A type with the same display name already exists."]);
        }

        if (string.IsNullOrWhiteSpace(viewModel.Name))
        {
            ModelState.AddModelError("Name", S["The technical name can't be empty."]);
        }

        if (!string.IsNullOrWhiteSpace(viewModel.Name) && !char.IsLetter(viewModel.Name[0]))
        {
            ModelState.AddModelError("Name", S["The technical name must start with a letter."]);
        }

        if (!string.Equals(viewModel.Name, viewModel.Name.ToSafeName(), StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError("Name", S["The technical name contains invalid characters."]);
        }

        if (viewModel.Name.IsReservedContentName())
        {
            ModelState.AddModelError("Name", S["The technical name is reserved for internal use."]);
        }

        if (types.Any(t => string.Equals(t.Name.Trim(), viewModel.Name.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            ModelState.AddModelError("Name", S["A type with the same technical name already exists."]);
        }

        if (!ModelState.IsValid)
        {
            await _documentStore.CancelAsync();
            return View(viewModel);
        }

        var contentTypeDefinition = await _contentDefinitionService.AddTypeAsync(viewModel.Name, viewModel.DisplayName);

        var typeViewModel = new EditTypeViewModel(contentTypeDefinition);

        await _notifier.SuccessAsync(H["The \"{0}\" content type has been created.", typeViewModel.DisplayName]);

        return RedirectToAction("AddPartsTo", new { id = typeViewModel.Name });
    }

    [Admin("ContentTypes/Edit/{id}", "EditType")]
    public async Task<ActionResult> Edit(string id)
    {
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.EditContentTypes))
        {
            return Forbid();
        }

        var typeViewModel = await GetTypeAsync(id);

        if (typeViewModel == null)
        {
            return NotFound();
        }

        typeViewModel.Editor = await _contentDefinitionDisplayManager.BuildTypeEditorAsync(typeViewModel.TypeDefinition, _updateModelAccessor.ModelUpdater);

        return View(typeViewModel);
    }

    [HttpPost, ActionName("Edit")]
    public async Task<ActionResult> EditPost(
        string id, EditTypeViewModel viewModel, [Bind(Prefix = "submit.Save")] string submitSave)
    {
        var stayOnSamePage = submitSave == "SaveAndContinue";
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.EditContentTypes))
        {
            return Forbid();
        }

        var contentTypeDefinition = await _contentDefinitionManager.LoadTypeDefinitionAsync(id);

        if (contentTypeDefinition == null)
        {
            return NotFound();
        }

        viewModel.Settings = contentTypeDefinition.Settings;
        viewModel.TypeDefinition = contentTypeDefinition;
        viewModel.DisplayName = contentTypeDefinition.DisplayName;
        viewModel.Editor = await _contentDefinitionDisplayManager.UpdateTypeEditorAsync(contentTypeDefinition, _updateModelAccessor.ModelUpdater);

        if (!ModelState.IsValid)
        {
            await _documentStore.CancelAsync();

            return View(viewModel);
        }
        else
        {
            var ownedPartDefinition = await _contentDefinitionManager.LoadPartDefinitionAsync(contentTypeDefinition.Name);
            if (ownedPartDefinition != null && viewModel.OrderedFieldNames != null)
            {
                await _contentDefinitionService.AlterPartFieldsOrderAsync(ownedPartDefinition, viewModel.OrderedFieldNames);
            }

            await _contentDefinitionService.AlterTypePartsOrderAsync(contentTypeDefinition, viewModel.OrderedPartNames);

            await _notifier.SuccessAsync(H["Content type updated successfully."]);
        }

        return stayOnSamePage
            ? RedirectToAction(nameof(Edit), new { id })
            : RedirectToAction(nameof(List));
    }

    [HttpPost]
    public async Task<ActionResult> Delete(string id)
    {
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.EditContentTypes))
        {
            return Forbid();
        }

        var typeViewModel = await LoadTypeAsync(id);

        if (typeViewModel == null)
        {
            return NotFound();
        }

        await _contentDefinitionService.RemoveTypeAsync(id, true);

        await _notifier.SuccessAsync(H["\"{0}\" has been removed.", typeViewModel.DisplayName]);

        return RedirectToAction(nameof(List));
    }

    [Admin("ContentTypes/AddPartsTo/{id}", "AddPartsTo")]
    public async Task<ActionResult> AddPartsTo(string id)
    {
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.EditContentTypes))
        {
            return Forbid();
        }

        var typeViewModel = await GetTypeAsync(id);

        if (typeViewModel == null)
        {
            return NotFound();
        }

        var typePartNames = new HashSet<string>(typeViewModel.TypeDefinition.Parts.Select(p => p.IsNamedPart() ? p.Name : p.PartDefinition.Name));

        var viewModel = new AddPartsViewModel
        {
            Type = typeViewModel,
            PartSelections = (await GetPartsAsync(metadataPartsOnly: false))
                .Where(cpd => !typePartNames.Contains(cpd.Name, StringComparer.OrdinalIgnoreCase) && cpd.PartDefinition != null && cpd.PartDefinition.GetSettings<ContentPartSettings>().Attachable)
                .Select(cpd => new PartSelectionViewModel { PartName = cpd.Name, PartDisplayName = cpd.DisplayName, PartDescription = cpd.Description })
                .ToList(),
        };

        viewModel.Editor = await _addPartsDisplayManager.BuildEditorAsync(viewModel, _updateModelAccessor.ModelUpdater, isNew: true);

        return View(viewModel);
    }

    [Admin("ContentTypes/AddReusablePartTo/{id}", "AddReusablePartTo")]
    public async Task<ActionResult> AddReusablePartTo(string id)
    {
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.EditContentTypes))
        {
            return Forbid();
        }

        var typeViewModel = await GetTypeAsync(id);

        if (typeViewModel == null)
        {
            return NotFound();
        }

        var reusableParts = (await GetPartsAsync(metadataPartsOnly: false))
                .Where(cpd => cpd.PartDefinition != null &&
                    cpd.PartDefinition.GetSettings<ContentPartSettings>().Attachable &&
                    cpd.PartDefinition.GetSettings<ContentPartSettings>().Reusable);

        var viewModel = new AddReusablePartViewModel
        {
            Type = typeViewModel,
            PartSelections = reusableParts
                .Select(cpd => new PartSelectionViewModel { PartName = cpd.Name, PartDisplayName = cpd.DisplayName, PartDescription = cpd.Description })
                .ToList(),
            SelectedPartName = reusableParts.FirstOrDefault()?.Name,
        };

        viewModel.Editor = await _addReusablePartDisplayManager.BuildEditorAsync(viewModel, _updateModelAccessor.ModelUpdater, isNew: true);

        return View(viewModel);
    }

    [HttpPost, ActionName("AddPartsTo")]
    public async Task<ActionResult> AddPartsToPOST(string id, [Bind(Prefix = "submit.AddAndConfigure")] string submitAddAndConfigure)
    {
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.EditContentTypes))
        {
            return Forbid();
        }

        var typeViewModel = await LoadTypeAsync(id);

        if (typeViewModel == null)
        {
            return NotFound();
        }

        var viewModel = new AddPartsViewModel();
        if (!await TryUpdateModelAsync(viewModel))
        {
            return await AddPartsTo(id);
        }

        viewModel.Editor = await _addPartsDisplayManager.UpdateEditorAsync(viewModel, _updateModelAccessor.ModelUpdater, isNew: true);

        if (!string.IsNullOrEmpty(submitAddAndConfigure))
        {
            var typePartNames = new HashSet<string>(typeViewModel.TypeDefinition.Parts.Select(p => p.IsNamedPart() ? p.Name : p.PartDefinition.Name));
            var partToConfigure = (await GetPartsAsync(metadataPartsOnly: false))
                .FirstOrDefault(cpd =>
                    cpd.PartDefinition != null &&
                    cpd.PartDefinition.GetSettings<ContentPartSettings>().Attachable &&
                    !typePartNames.Contains(cpd.Name, StringComparer.OrdinalIgnoreCase) &&
                    string.Equals(cpd.Name, submitAddAndConfigure, StringComparison.OrdinalIgnoreCase));

            if (partToConfigure == null)
            {
                ModelState.AddModelError(string.Empty, S["The selected part is no longer available."]);
                await _documentStore.CancelAsync();
                return await AddPartsTo(id);
            }

            await _contentDefinitionService.AddPartToTypeAsync(partToConfigure.Name, typeViewModel.Name);
            await _notifier.SuccessAsync(H["The \"{0}\" part has been added.", partToConfigure.DisplayName]);

            return RedirectToAction(nameof(EditTypePart), new { id, name = partToConfigure.Name });
        }

        var partsToAdd = viewModel.PartSelections.Where(ps => ps.IsSelected).Select(ps => ps.PartName);

        if (!partsToAdd.Any())
        {
            return NotFound();
        }

        foreach (var partToAdd in partsToAdd)
        {
            await _contentDefinitionService.AddPartToTypeAsync(partToAdd, typeViewModel.Name);
        }

        await _notifier.SuccessAsync(H.Plural(partsToAdd.Count(), "The \"{1}\" part has been added.", "The following parts have been added: {1}.", string.Join(", ", partsToAdd)));

        if (!ModelState.IsValid)
        {
            await _documentStore.CancelAsync();
            return await AddPartsTo(id);
        }

        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost, ActionName("AddReusablePartTo")]
    public async Task<ActionResult> AddReusablePartToPOST(string id, [Bind(Prefix = "submit.Save")] string submitSave)
    {
        var saveAndConfigure = submitSave == "SaveAndConfigure";
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.EditContentTypes))
        {
            return Forbid();
        }

        var typeViewModel = await LoadTypeAsync(id);

        if (typeViewModel == null)
        {
            return NotFound();
        }

        var viewModel = new AddReusablePartViewModel();
        if (!await TryUpdateModelAsync(viewModel))
        {
            return await AddReusablePartTo(id);
        }

        viewModel.Editor = await _addReusablePartDisplayManager.UpdateEditorAsync(viewModel, _updateModelAccessor.ModelUpdater, isNew: true);

        viewModel.DisplayName = viewModel.DisplayName?.Trim() ?? string.Empty;
        viewModel.Name ??= string.Empty;

        if (string.IsNullOrWhiteSpace(viewModel.DisplayName))
        {
            ModelState.AddModelError("DisplayName", S["The display name can't be empty."]);
        }

        if (typeViewModel.TypeDefinition.Parts.Any(f => string.Equals(f.DisplayName().Trim(), viewModel.DisplayName.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            ModelState.AddModelError("DisplayName", S["A part with the same display name already exists."]);
        }

        if (!string.IsNullOrWhiteSpace(viewModel.Name) && !char.IsLetter(viewModel.Name[0]))
        {
            ModelState.AddModelError("Name", S["The technical name must start with a letter."]);
        }

        if (!string.Equals(viewModel.Name, viewModel.Name.ToSafeName(), StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError("Name", S["The technical name contains invalid characters."]);
        }

        if (viewModel.Name.IsReservedContentName())
        {
            ModelState.AddModelError("Name", S["The technical name is reserved for internal use."]);
        }

        if (string.IsNullOrWhiteSpace(viewModel.Name))
        {
            ModelState.AddModelError("Name", S["The technical name can't be empty."]);
        }

        if (typeViewModel.TypeDefinition.Parts.Any(f => string.Equals(f.Name.Trim(), viewModel.Name.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            ModelState.AddModelError("Name", S["A part with the same technical name already exists."]);
        }

        if (!ModelState.IsValid)
        {
            await _documentStore.CancelAsync();
            return await AddReusablePartTo(id);
        }

        var partToAdd = viewModel.SelectedPartName;

        await _contentDefinitionService.AddReusablePartToTypeAsync(viewModel.Name, viewModel.DisplayName, viewModel.Description, partToAdd, typeViewModel.Name);

        await _notifier.SuccessAsync(H["The \"{0}\" part has been added.", partToAdd]);

        if (saveAndConfigure)
        {
            return RedirectToAction(nameof(EditTypePart), new { id, name = viewModel.Name });
        }

        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost, ActionName("RemovePart")]
    [Admin("ContentTypes/{id}/ContentParts/{name}/Remove", "RemovePart")]
    public async Task<ActionResult> RemovePart(string id, string name)
    {
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.EditContentTypes))
        {
            return Forbid();
        }

        var typeViewModel = await LoadTypeAsync(id);

        if (typeViewModel == null)
        {
            return NotFound();
        }

        var partDefinition = typeViewModel.TypeDefinition.Parts.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));

        if (partDefinition == null)
        {
            return NotFound();
        }

        await _contentDefinitionService.RemovePartFromTypeAsync(name, id);

        await _notifier.SuccessAsync(H["The \"{0}\" part has been removed.", name]);

        return RedirectToAction(nameof(Edit), new { id });
    }

    #endregion Types

    #region Parts

    [Admin("ContentTypes/ListParts", "ListContentParts")]
    public async Task<ActionResult> ListParts()
    {
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.ViewContentTypes))
        {
            return Forbid();
        }

        var model = new ListContentPartsViewModel
        {
            // Only user-defined parts (not code as they are not configurable).
            Parts = await GetPartsAsync(metadataPartsOnly: true),
        };

        // The AdminList shape renders the parts with the configured layout (List, Grid, ...).
        model.List = new AdminListContext<ContentPartEntry>
        {
            Source = model.Parts.Select(part => new ContentPartEntry { Name = part.Name, DisplayName = part.PartDefinition.DisplayName(), Description = part.Description, PartDefinition = part.PartDefinition }).ToArray(),
        };

        return View(model);
    }

    [Admin("ContentParts/Create", "CreatePart")]
    public async Task<ActionResult> CreatePart(string suggestion)
    {
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.EditContentTypes))
        {
            return Forbid();
        }

        var viewModel = new CreatePartViewModel { Name = suggestion.ToSafeName() };

        viewModel.Editor = await _createPartDisplayManager.BuildEditorAsync(viewModel, _updateModelAccessor.ModelUpdater, isNew: true);

        return View(viewModel);
    }

    [HttpPost, ActionName("CreatePart")]
    public async Task<ActionResult> CreatePartPOST(CreatePartViewModel viewModel)
    {
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.EditContentTypes))
        {
            return Forbid();
        }

        viewModel.Editor = await _createPartDisplayManager.UpdateEditorAsync(viewModel, _updateModelAccessor.ModelUpdater, isNew: true);

        viewModel.Name ??= string.Empty;

        if (string.IsNullOrWhiteSpace(viewModel.Name))
        {
            ModelState.AddModelError("Name", S["The technical name can't be empty."]);
        }

        if ((await LoadPartsAsync(false)).Any(p => string.Equals(p.Name.Trim(), viewModel.Name.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            ModelState.AddModelError("Name", S["A part with the same technical name already exists."]);
        }

        if (!string.IsNullOrWhiteSpace(viewModel.Name) && !char.IsLetter(viewModel.Name[0]))
        {
            ModelState.AddModelError("Name", S["The technical name must start with a letter."]);
        }

        if (!string.Equals(viewModel.Name, viewModel.Name.ToSafeName(), StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError("Name", S["The technical name contains invalid characters."]);
        }

        if (viewModel.Name.IsReservedContentName())
        {
            ModelState.AddModelError("Name", S["The technical name is reserved for internal use."]);
        }

        if (!ModelState.IsValid)
        {
            return View(viewModel);
        }

        var partViewModel = await AddPartAsync(viewModel);

        if (partViewModel == null)
        {
            await _notifier.InformationAsync(H["The content part could not be created."]);
            return View(viewModel);
        }

        await _notifier.SuccessAsync(H["The \"{0}\" content part has been created.", partViewModel.Name]);

        return RedirectToAction(nameof(EditPart), new { id = partViewModel.Name });
    }

    [Admin("ContentParts/Edit/{id}", "EditPart")]
    public async Task<ActionResult> EditPart(string id)
    {
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.EditContentTypes))
        {
            return Forbid();
        }

        var contentPartDefinition = await _contentDefinitionManager.GetPartDefinitionAsync(id);

        if (contentPartDefinition == null)
        {
            return NotFound();
        }

        var viewModel = new EditPartViewModel(contentPartDefinition)
        {
            Editor = await _contentDefinitionDisplayManager.BuildPartEditorAsync(contentPartDefinition, _updateModelAccessor.ModelUpdater),
        };

        return View(viewModel);
    }

    [HttpPost, ActionName("EditPart")]
    public async Task<ActionResult> EditPartPOST(string id, string[] orderedFieldNames)
    {
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.EditContentTypes))
        {
            return Forbid();
        }

        var contentPartDefinition = await _contentDefinitionManager.LoadPartDefinitionAsync(id);

        if (contentPartDefinition == null)
        {
            return NotFound();
        }

        var viewModel = new EditPartViewModel(contentPartDefinition)
        {
            Editor = await _contentDefinitionDisplayManager.UpdatePartEditorAsync(contentPartDefinition, _updateModelAccessor.ModelUpdater),
        };

        if (!ModelState.IsValid)
        {
            await _documentStore.CancelAsync();
            return View(viewModel);
        }
        else
        {
            await _contentDefinitionService.AlterPartFieldsOrderAsync(contentPartDefinition, orderedFieldNames);
            await _notifier.SuccessAsync(H["The settings of \"{0}\" have been saved.", contentPartDefinition.Name]);
        }

        return RedirectToAction(nameof(EditPart), new { id });
    }

    [HttpPost]
    public async Task<ActionResult> DeletePart(string id)
    {
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.EditContentTypes))
        {
            return Forbid();
        }

        var partViewModel = await LoadPartAsync(id);

        if (partViewModel == null)
        {
            return NotFound();
        }

        await _contentDefinitionService.RemovePartAsync(id);

        await _notifier.InformationAsync(H["\"{0}\" has been removed.", partViewModel.DisplayName]);

        return RedirectToAction(nameof(ListParts));
    }

    [Admin("ContentTypes/AddFieldsTo/{id}", "AddFieldsTo")]
    public async Task<ActionResult> AddFieldTo(string id, string returnUrl = null)
    {
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.EditContentTypes))
        {
            return Forbid();
        }

        var fields = GetFields().ToList();

        if (fields.Count == 0)
        {
            await _notifier.WarningAsync(H["There are no fields."]);

            return RedirectToAction(nameof(List));
        }

        var partViewModel = await LoadPartAsync(id);

        if (partViewModel == null)
        {
            return NotFound();
        }

        var viewModel = new AddFieldViewModel
        {
            Part = partViewModel.PartDefinition,
            Fields = fields.Select(field => field.Name).OrderBy(name => name).ToList(),
        };

        viewModel.Editor = await _addFieldDisplayManager.BuildEditorAsync(viewModel, _updateModelAccessor.ModelUpdater, isNew: true);

        ViewData["ReturnUrl"] = returnUrl;
        return View(viewModel);
    }

    [HttpPost, ActionName("AddFieldTo")]
    public async Task<ActionResult> AddFieldToPOST(AddFieldViewModel viewModel, string id, string returnUrl = null, [Bind(Prefix = "submit.Save")] string submitSave = null)
    {
        var saveAndConfigure = submitSave == "SaveAndConfigure";
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.EditContentTypes))
        {
            return Forbid();
        }

        var partViewModel = await LoadPartAsync(id);

        if (partViewModel == null)
        {
            return NotFound();
        }

        var fields = GetFields().ToList();

        if (!fields.Any(field => string.Equals(field.Name, viewModel.FieldTypeName, StringComparison.OrdinalIgnoreCase)))
        {
            return NotFound();
        }

        var partDefinition = partViewModel.PartDefinition;

        viewModel.Part = partDefinition;
        viewModel.Fields = fields.Select(x => x.Name).OrderBy(x => x).ToList();
        viewModel.Editor = await _addFieldDisplayManager.UpdateEditorAsync(viewModel, _updateModelAccessor.ModelUpdater, isNew: true);

        viewModel.DisplayName = viewModel.DisplayName?.Trim() ?? string.Empty;
        viewModel.Name ??= string.Empty;

        if (string.IsNullOrWhiteSpace(viewModel.DisplayName))
        {
            ModelState.AddModelError("DisplayName", S["The display name can't be empty."]);
        }

        if (partDefinition.Fields.Any(f => string.Equals(f.DisplayName().Trim(), viewModel.DisplayName.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            ModelState.AddModelError("DisplayName", S["A field with the same display name already exists."]);
        }

        if (string.IsNullOrWhiteSpace(viewModel.Name))
        {
            ModelState.AddModelError("Name", S["The technical name can't be empty."]);
        }

        if (partDefinition.Fields.Any(f => string.Equals(f.Name.Trim(), viewModel.Name.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            ModelState.AddModelError("Name", S["A field with the same technical name already exists."]);
        }

        if (!string.IsNullOrWhiteSpace(viewModel.Name) && !char.IsLetter(viewModel.Name[0]))
        {
            ModelState.AddModelError("Name", S["The technical name must start with a letter."]);
        }

        if (!string.Equals(viewModel.Name, viewModel.Name.ToSafeName(), StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError("Name", S["The technical name contains invalid characters."]);
        }

        if (!ModelState.IsValid)
        {
            await _documentStore.CancelAsync();

            ViewData["ReturnUrl"] = returnUrl;
            return View(viewModel);
        }

        await _contentDefinitionService.AddFieldToPartAsync(viewModel.Name, viewModel.DisplayName, viewModel.FieldTypeName, partDefinition.Name);

        await _notifier.SuccessAsync(H["The field \"{0}\" has been added.", viewModel.DisplayName]);

        if (saveAndConfigure)
        {
            return RedirectToAction(nameof(EditField), new
            {
                id,
                name = viewModel.Name,
                returnUrl = !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : null,
            });
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return this.Redirect(returnUrl, true);
        }
        else
        {
            return RedirectToAction(nameof(EditField), new { id, name = viewModel.Name });
        }
    }

    [Admin("ContentParts/{id}/Fields/{name}/Edit", "EditField")]
    public async Task<ActionResult> EditField(string id, string name, string returnUrl = null)
    {
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.EditContentTypes))
        {
            return Forbid();
        }

        var partViewModel = await GetPartAsync(id);

        if (partViewModel == null)
        {
            return NotFound();
        }

        var partFieldDefinition = partViewModel.PartDefinition.Fields.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));

        if (partFieldDefinition?.FieldDefinition?.Name == null
            || !GetFields().Any(field => string.Equals(field.Name, partFieldDefinition.FieldDefinition.Name, StringComparison.OrdinalIgnoreCase)))
        {
            return NotFound();
        }

        var viewModel = new EditFieldViewModel
        {
            Name = partFieldDefinition.Name,
            Editor = partFieldDefinition.Editor(),
            DisplayMode = partFieldDefinition.DisplayMode(),
            DisplayName = partFieldDefinition.DisplayName(),
            PartFieldDefinition = partFieldDefinition,
            Shape = await _contentDefinitionDisplayManager.BuildPartFieldEditorAsync(partFieldDefinition, _updateModelAccessor.ModelUpdater),
        };

        ViewData["ReturnUrl"] = returnUrl;
        return View(viewModel);
    }

    [HttpPost, ActionName("EditField")]
    [FormValueRequired("submit.Save")]
    public async Task<ActionResult> EditFieldPOST(string id, EditFieldViewModel viewModel, string returnUrl = null)
    {
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.EditContentTypes))
        {
            return Forbid();
        }

        if (viewModel == null)
        {
            return NotFound();
        }

        var partViewModel = await LoadPartAsync(id);

        if (partViewModel == null)
        {
            return NotFound();
        }

        var field = (await _contentDefinitionManager.LoadPartDefinitionAsync(id)).Fields.FirstOrDefault(x => string.Equals(x.Name, viewModel.Name, StringComparison.OrdinalIgnoreCase));

        if (field == null)
        {
            return NotFound();
        }

        viewModel.PartFieldDefinition = field;

        if (field.DisplayName() != viewModel.DisplayName)
        {
            // prevent null reference exception in validation
            viewModel.DisplayName = viewModel.DisplayName?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(viewModel.DisplayName))
            {
                ModelState.AddModelError("DisplayName", S["The display name can't be empty."]);
            }

            if ((await LoadPartAsync(partViewModel.Name)).PartDefinition.Fields.Any(t => t.Name != viewModel.Name && string.Equals(t.DisplayName().Trim(), viewModel.DisplayName.Trim(), StringComparison.OrdinalIgnoreCase)))
            {
                ModelState.AddModelError("DisplayName", S["A field with the same display name already exists."]);
            }

            if (!ModelState.IsValid)
            {
                // Calls update to build editor shape with the display name validation failures, and other validation errors.
                viewModel.Shape = await _contentDefinitionDisplayManager.UpdatePartFieldEditorAsync(field, _updateModelAccessor.ModelUpdater);
                await _documentStore.CancelAsync();

                ViewData["ReturnUrl"] = returnUrl;
                return View(viewModel);
            }

            await _notifier.InformationAsync(H["Display name changed to {0}.", viewModel.DisplayName]);
        }

        await _contentDefinitionService.AlterFieldAsync(new AlterFieldContext
        {
            PartName = partViewModel.Name,
            FieldName = viewModel.Name,
            DisplayName = viewModel.DisplayName,
            Editor = viewModel.Editor,
            DisplayMode = viewModel.DisplayMode,
        });

        // Refresh the local field variable in case it has been altered
        field = (await _contentDefinitionManager.LoadPartDefinitionAsync(id)).Fields.FirstOrDefault(x => string.Equals(x.Name, viewModel.Name, StringComparison.OrdinalIgnoreCase));

        viewModel.Shape = await _contentDefinitionDisplayManager.UpdatePartFieldEditorAsync(field, _updateModelAccessor.ModelUpdater);

        if (!ModelState.IsValid)
        {
            await _documentStore.CancelAsync();

            ViewData["ReturnUrl"] = returnUrl;
            return View(viewModel);
        }
        else
        {
            await _notifier.SuccessAsync(H["The \"{0}\" field settings have been saved.", field.DisplayName()]);
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return this.Redirect(returnUrl, true);
        }
        else
        {
            // Redirect to the type editor if a type exists with this name
            var typeViewModel = await LoadTypeAsync(id);
            if (typeViewModel != null)
            {
                return RedirectToAction(nameof(Edit), new { id });
            }

            return RedirectToAction(nameof(EditPart), new { id });
        }
    }

    [HttpPost, ActionName("RemoveFieldFrom")]
    public async Task<ActionResult> RemoveFieldFromPOST(string id, string name)
    {
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.EditContentTypes))
        {
            return Forbid();
        }

        var partViewModel = await LoadPartAsync(id);

        if (partViewModel == null)
        {
            return NotFound();
        }

        var field = partViewModel.PartDefinition.Fields.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));

        if (field == null)
        {
            return NotFound();
        }

        await _contentDefinitionService.RemoveFieldFromPartAsync(name, partViewModel.Name);

        await _notifier.SuccessAsync(H["The \"{0}\" field has been removed.", field.DisplayName()]);

        if (await LoadTypeAsync(id) != null)
        {
            return RedirectToAction(nameof(Edit), new { id });
        }

        return RedirectToAction(nameof(EditPart), new { id });
    }

    #endregion Parts

    #region Type Parts

    [Admin("ContentTypes/{id}/ContentParts/{name}/Edit", "EditTypePart")]
    public async Task<ActionResult> EditTypePart(string id, string name)
    {
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.EditContentTypes))
        {
            return Forbid();
        }

        var typeDefinition = await _contentDefinitionManager.GetTypeDefinitionAsync(id);

        if (typeDefinition == null)
        {
            return NotFound();
        }

        var typePartDefinition = typeDefinition.Parts.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));

        if (typePartDefinition == null)
        {
            return NotFound();
        }

        var typePartViewModel = new EditTypePartViewModel
        {
            Name = typePartDefinition.Name,
            Editor = typePartDefinition.Editor(),
            DisplayMode = typePartDefinition.DisplayMode(),
            DisplayName = typePartDefinition.DisplayName(),
            Description = typePartDefinition.Description(),
            TypePartDefinition = typePartDefinition,
            Shape = await _contentDefinitionDisplayManager.BuildTypePartEditorAsync(typePartDefinition, _updateModelAccessor.ModelUpdater),
        };

        return View(typePartViewModel);
    }

    [HttpPost, ActionName("EditTypePart")]
    [FormValueRequired("submit.Save")]
    public async Task<ActionResult> EditTypePartPOST(string id, EditTypePartViewModel viewModel)
    {
        if (!await _authorizationService.AuthorizeAsync(User, ContentTypesPermissions.EditContentTypes))
        {
            return Forbid();
        }

        if (viewModel == null)
        {
            return NotFound();
        }

        var typeDefinition = await _contentDefinitionManager.LoadTypeDefinitionAsync(id);

        if (typeDefinition == null)
        {
            return NotFound();
        }

        var part = typeDefinition.Parts.FirstOrDefault(x => string.Equals(x.Name, viewModel.Name, StringComparison.OrdinalIgnoreCase));

        if (part == null)
        {
            return NotFound();
        }

        viewModel.TypePartDefinition = part;

        // The display name of a part that isn't reusable can't be edited here. Keep the one stored on the content type,
        // if any, rather than a copy of the name of the part, which would hide a later change of that name.
        var displayName = part.GetSettings<ContentTypePartSettings>().DisplayName;

        if (part.PartDefinition.IsReusable())
        {
            if (part.DisplayName() != viewModel.DisplayName)
            {
                // Prevent null reference exception in validation
                viewModel.DisplayName = viewModel.DisplayName?.Trim() ?? string.Empty;

                if (string.IsNullOrWhiteSpace(viewModel.DisplayName))
                {
                    ModelState.AddModelError("DisplayName", S["The display name can't be empty."]);
                }

                if (typeDefinition.Parts.Any(t => t.Name != viewModel.Name && string.Equals(t.DisplayName()?.Trim(), viewModel.DisplayName.Trim(), StringComparison.OrdinalIgnoreCase)))
                {
                    ModelState.AddModelError("DisplayName", S["A part with the same display name already exists."]);
                }

                if (!ModelState.IsValid)
                {
                    viewModel.Shape = await _contentDefinitionDisplayManager.UpdateTypePartEditorAsync(part, _updateModelAccessor.ModelUpdater);
                    await _documentStore.CancelAsync();
                    return View(viewModel);
                }

                displayName = viewModel.DisplayName;
            }
        }
        else
        {
            viewModel.DisplayName = part.DisplayName();
        }

        await _contentDefinitionService.AlterTypePartAsync(new AlterTypePartContext
        {
            TypeName = viewModel.TypePartDefinition.ContentTypeDefinition.Name,
            PartDefinition = viewModel.TypePartDefinition.PartDefinition,
            PartName = viewModel.Name,
            DisplayName = displayName,
            Description = viewModel.Description,
            Editor = viewModel.Editor,
            DisplayMode = viewModel.DisplayMode,
        });

        // Refresh the local part variable in case it has been altered
        part = (await _contentDefinitionManager.LoadTypeDefinitionAsync(id)).Parts.FirstOrDefault(x => string.Equals(x.Name, viewModel.Name, StringComparison.OrdinalIgnoreCase));

        viewModel.Shape = await _contentDefinitionDisplayManager.UpdateTypePartEditorAsync(part, _updateModelAccessor.ModelUpdater);

        if (!ModelState.IsValid)
        {
            await _documentStore.CancelAsync();
            return View(viewModel);
        }
        else
        {
            await _notifier.SuccessAsync(H["The \"{0}\" part settings have been saved.", part.DisplayName()]);
        }

        return RedirectToAction(nameof(Edit), new { id });
    }

    #endregion Type Parts

    #region Private Helper Methods

    private async Task<IEnumerable<EditTypeViewModel>> LoadTypesAsync()
        => (await _contentDefinitionManager.LoadTypeDefinitionsAsync())
            .Select(ctd => new EditTypeViewModel(ctd))
            .OrderBy(m => m.DisplayName);

    private async Task<IEnumerable<EditTypeViewModel>> GetTypesAsync()
        => (await _contentDefinitionManager.ListTypeDefinitionsAsync())
            .Select(ctd => new EditTypeViewModel(ctd))
            .OrderBy(m => m.DisplayName);

    private async Task<EditTypeViewModel> LoadTypeAsync(string name)
    {
        var contentTypeDefinition = await _contentDefinitionManager.LoadTypeDefinitionAsync(name);

        if (contentTypeDefinition == null)
        {
            return null;
        }

        return new EditTypeViewModel(contentTypeDefinition);
    }

    private async Task<EditTypeViewModel> GetTypeAsync(string name)
    {
        var contentTypeDefinition = await _contentDefinitionManager.GetTypeDefinitionAsync(name);

        if (contentTypeDefinition == null)
        {
            return null;
        }

        return new EditTypeViewModel(contentTypeDefinition);
    }

    private async Task<IEnumerable<EditPartViewModel>> LoadPartsAsync(bool metadataPartsOnly)
    {
        var typeNames = new HashSet<string>((await LoadTypesAsync()).Select(ctd => ctd.Name));

        // User-defined parts.
        // Except for those parts with the same name as a type (implicit type's part or a mistake).
        var userContentParts = (await _contentDefinitionManager.LoadPartDefinitionsAsync())
            .Where(cpd => !typeNames.Contains(cpd.Name))
            .Select(cpd => new EditPartViewModel(cpd))
            .ToDictionary(k => k.Name);

        // Code-defined parts.
        var codeDefinedParts = metadataPartsOnly
            ? []
            : _contentPartTypes
                .Where(cpd => !userContentParts.ContainsKey(cpd.Name))
                .Select(cpi => new EditPartViewModel
                {
                    Name = cpi.Name,
                    DisplayName = cpi.Name,
                }).ToList();

        // Order by display name.
        return codeDefinedParts
            .Union(userContentParts.Values)
            .OrderBy(m => m.DisplayName);
    }

    private async Task<IEnumerable<EditPartViewModel>> GetPartsAsync(bool metadataPartsOnly)
    {
        var typeNames = new HashSet<string>((await GetTypesAsync()).Select(ctd => ctd.Name));

        // User-defined parts.
        // Except for those parts with the same name as a type (implicit type's part or a mistake).
        var userContentParts = (await _contentDefinitionManager.ListPartDefinitionsAsync())
            .Where(cpd => !typeNames.Contains(cpd.Name))
            .Select(cpd => new EditPartViewModel(cpd))
            .ToDictionary(k => k.Name);

        // Code-defined parts.
        var codeDefinedParts = metadataPartsOnly
            ? []
            : _contentPartTypes
                .Where(cpd => !userContentParts.ContainsKey(cpd.Name))
                .Select(cpi => new EditPartViewModel
                {
                    Name = cpi.Name,
                    DisplayName = cpi.Name,
                }).ToList();

        // Order by display name.
        return codeDefinedParts
            .Union(userContentParts.Values)
            .OrderBy(m => m.DisplayName);
    }

    private async Task<EditPartViewModel> LoadPartAsync(string name)
    {
        var contentPartDefinition = await _contentDefinitionManager.LoadPartDefinitionAsync(name);

        if (contentPartDefinition == null)
        {
            var contentTypeDefinition = await _contentDefinitionManager.LoadTypeDefinitionAsync(name);

            if (contentTypeDefinition == null)
            {
                return null;
            }

            contentPartDefinition = new ContentPartDefinition(name);
        }

        return new EditPartViewModel(contentPartDefinition);
    }

    private async Task<EditPartViewModel> GetPartAsync(string name)
    {
        var contentPartDefinition = await _contentDefinitionManager.GetPartDefinitionAsync(name);

        if (contentPartDefinition == null)
        {
            var contentTypeDefinition = await _contentDefinitionManager.GetTypeDefinitionAsync(name);

            if (contentTypeDefinition == null)
            {
                return null;
            }

            contentPartDefinition = new ContentPartDefinition(name);
        }

        return new EditPartViewModel(contentPartDefinition);
    }

    private async Task<EditPartViewModel> AddPartAsync(CreatePartViewModel partViewModel)
    {
        var partDefinition = await _contentDefinitionService.AddPartAsync(partViewModel.Name);

        return partDefinition != null ? new EditPartViewModel(partDefinition) : null;
    }

    private IEnumerable<Type> GetFields()
        => _contentFieldTypes;

    #endregion Private Helper Methods
}
