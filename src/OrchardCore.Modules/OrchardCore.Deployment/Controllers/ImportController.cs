using System.IO.Compression;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using OrchardCore.Admin;
using OrchardCore.Deployment.Services;
using OrchardCore.Deployment.ViewModels;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.FileStorage;
using OrchardCore.Mvc.Utilities;
using OrchardCore.Recipes.Models;

namespace OrchardCore.Deployment.Controllers;

[Admin("DeploymentPlan/Import/{action}", "DeploymentPlanImport{action}")]
public sealed class ImportController : Controller
{
    private readonly IDeploymentManager _deploymentManager;
    private readonly IAuthorizationService _authorizationService;
    private readonly INotifier _notifier;
    private readonly ILogger _logger;
    private readonly FileCreationService _fileCreationService;
    private readonly ITempDirectoryProvider _tempDirectoryProvider;
    private readonly IDisplayManager<ImportPackageViewModel> _packageDisplayManager;
    private readonly IDisplayManager<ImportJsonViewModel> _jsonDisplayManager;
    private readonly IUpdateModelAccessor _updateModelAccessor;

    internal readonly IHtmlLocalizer H;
    internal readonly IStringLocalizer S;

    public ImportController(
        IDeploymentManager deploymentManager,
        IAuthorizationService authorizationService,
        FileCreationService fileCreationService,
        ITempDirectoryProvider tempDirectoryProvider,
        IDisplayManager<ImportPackageViewModel> packageDisplayManager,
        IDisplayManager<ImportJsonViewModel> jsonDisplayManager,
        IUpdateModelAccessor updateModelAccessor,
        INotifier notifier,
        ILogger<ImportController> logger,
        IHtmlLocalizer<ImportController> htmlLocalizer,
        IStringLocalizer<ImportController> stringLocalizer
    )
    {
        _deploymentManager = deploymentManager;
        _authorizationService = authorizationService;
        _fileCreationService = fileCreationService;
        _tempDirectoryProvider = tempDirectoryProvider;
        _packageDisplayManager = packageDisplayManager;
        _jsonDisplayManager = jsonDisplayManager;
        _updateModelAccessor = updateModelAccessor;
        _notifier = notifier;
        _logger = logger;
        H = htmlLocalizer;
        S = stringLocalizer;
    }

    public async Task<IActionResult> Index()
    {
        if (!await _authorizationService.AuthorizeAsync(User, DeploymentPermissions.Import))
        {
            return Forbid();
        }

        var model = new ImportPackageViewModel();

        model.Editor = await _packageDisplayManager.BuildEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: true);

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Index(ImportPackageViewModel model)
    {
        if (!await _authorizationService.AuthorizeAsync(User, DeploymentPermissions.Import))
        {
            return Forbid();
        }

        model.Editor = await _packageDisplayManager.UpdateEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: true);

        ValidateUploadedFile(model.ImportedPackage);

        if (ModelState.IsValid && await ExecuteImportAsync(
            folder => PrepareFilePackageAsync(model.ImportedPackage, folder),
            nameof(model.ImportedPackage)))
        {
            await _notifier.SuccessAsync(H["Deployment package imported."]);

            return RedirectToAction(nameof(Index));
        }

        return View(model);
    }

    public async Task<IActionResult> Json()
    {
        if (!await _authorizationService.AuthorizeAsync(User, DeploymentPermissions.Import))
        {
            return Forbid();
        }

        var model = new ImportJsonViewModel();

        model.Editor = await _jsonDisplayManager.BuildEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: true);

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Json(ImportJsonViewModel model)
    {
        if (!await _authorizationService.AuthorizeAsync(User, DeploymentPermissions.Import))
        {
            return Forbid();
        }

        model.Editor = await _jsonDisplayManager.UpdateEditorAsync(model, _updateModelAccessor.ModelUpdater, isNew: true);

        if (!model.Json.IsJson(JOptions.Document))
        {
            ModelState.AddModelError(nameof(model.Json), S["The recipe is written in an incorrect JSON format."]);
        }

        if (ModelState.IsValid && await ExecuteImportAsync(
            async folder =>
            {
                await System.IO.File.WriteAllTextAsync(Path.Combine(folder, "Recipe.json"), model.Json, HttpContext.RequestAborted);

                return true;
            },
            nameof(model.Json)))
        {
            await _notifier.SuccessAsync(H["Recipe imported successfully!"]);

            return RedirectToAction(nameof(Json));
        }

        return View(model);
    }

    private void ValidateUploadedFile(IFormFile importedPackage)
    {
        if (importedPackage is null)
        {
            ModelState.AddModelError(nameof(ImportPackageViewModel.ImportedPackage), S["Please add a file to import."]);
            return;
        }

        if (!importedPackage.FileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) &&
            !importedPackage.FileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(ImportPackageViewModel.ImportedPackage), S["Only zip or JSON files are supported."]);
        }
    }

    private async Task<bool> PrepareFilePackageAsync(IFormFile importedPackage, string tempArchiveFolder)
    {
        var tempArchiveName = _tempDirectoryProvider.GetTempFileName(Path.GetExtension(importedPackage.FileName));

        try
        {
            await using var uploadedStream = importedPackage.OpenReadStream();
            await using var fileCreatingResult = await _fileCreationService.CreateAsync(
                new FileCreatingContext(importedPackage.FileName, importedPackage.Length, importedPackage.ContentType),
                uploadedStream,
                HttpContext.RequestAborted);

            if (!fileCreatingResult.Succeeded)
            {
                ModelState.AddModelError(
                    nameof(ImportPackageViewModel.ImportedPackage),
                    fileCreatingResult.ErrorMessage ?? S["The uploaded file '{0}' was rejected.", importedPackage.FileName]);

                return false;
            }

            await using (var stream = new FileStream(tempArchiveName, FileMode.Create))
            {
                await fileCreatingResult.Stream.CopyToAsync(stream, HttpContext.RequestAborted);
            }

            if (importedPackage.FileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            {
                ZipFile.ExtractToDirectory(tempArchiveName, tempArchiveFolder);
            }
            else
            {
                var json = await System.IO.File.ReadAllTextAsync(tempArchiveName, HttpContext.RequestAborted);

                if (!json.IsJson(JOptions.Document))
                {
                    ModelState.AddModelError(nameof(ImportPackageViewModel.ImportedPackage), S["The recipe is written in an incorrect JSON format."]);

                    return false;
                }

                System.IO.File.Move(tempArchiveName, Path.Combine(tempArchiveFolder, "Recipe.json"));
            }

            return true;
        }
        finally
        {
            if (System.IO.File.Exists(tempArchiveName))
            {
                System.IO.File.Delete(tempArchiveName);
            }
        }
    }

    private async Task<bool> ExecuteImportAsync(Func<string, Task<bool>> prepareFolderAsync, string errorKey)
    {
        var tempArchiveFolder = _tempDirectoryProvider.CreateTempSubdirectory();

        try
        {
            if (!await prepareFolderAsync(tempArchiveFolder))
            {
                return false;
            }

            using var fileProvider = new PhysicalFileProvider(tempArchiveFolder);
            await _deploymentManager.ImportDeploymentPackageAsync(fileProvider);

            return true;
        }
        catch (RecipeExecutionException e)
        {
            _logger.LogError(e, "Unable to import a recipe or deployment package.");

            ModelState.AddModelError(errorKey, S["The import failed with the following errors: {0}", string.Join(' ', e.StepResult?.Errors ?? [])]);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Unable to import a recipe or deployment package.");

            ModelState.AddModelError(string.Empty, S["An unexpected error occurred while importing the recipe."]);
        }
        finally
        {
            if (Directory.Exists(tempArchiveFolder))
            {
                Directory.Delete(tempArchiveFolder, true);
            }
        }

        return false;
    }
}
