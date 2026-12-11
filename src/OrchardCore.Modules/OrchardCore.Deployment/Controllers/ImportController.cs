using System.IO.Compression;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.AspNetCore.Mvc.ModelBinding;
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
    private readonly IDisplayManager<ImportRecipeViewModel> _importRecipeDisplayManager;
    private readonly IUpdateModelAccessor _updateModelAccessor;

    internal readonly IHtmlLocalizer H;
    internal readonly IStringLocalizer S;

    public ImportController(
        IDeploymentManager deploymentManager,
        IAuthorizationService authorizationService,
        FileCreationService fileCreationService,
        ITempDirectoryProvider tempDirectoryProvider,
        IDisplayManager<ImportRecipeViewModel> importRecipeDisplayManager,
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
        _importRecipeDisplayManager = importRecipeDisplayManager;
        _updateModelAccessor = updateModelAccessor;
        _notifier = notifier;
        _logger = logger;
        H = htmlLocalizer;
        S = stringLocalizer;
    }

    public async Task<IActionResult> Index()
    {
        if (!await _authorizationService.AuthorizeAsync(
            User,
            DeploymentPermissions.Import))
        {
            return Forbid();
        }

        var model = new ImportRecipeViewModel();

        model.Editor = await _importRecipeDisplayManager.BuildEditorAsync(
            model,
            _updateModelAccessor.ModelUpdater,
            isNew: true);

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Import(
        ImportRecipeViewModel model,
        IFormFile importedPackage)
    {
        if (!await _authorizationService.AuthorizeAsync(
            User,
            DeploymentPermissions.Import))
        {
            return Forbid();
        }

        model.Editor = await _importRecipeDisplayManager.UpdateEditorAsync(
            model,
            _updateModelAccessor.ModelUpdater,
            isNew: true);

        // Validate the selected import method before processing either input.
        if (ModelState.GetFieldValidationState(nameof(model.SelectedMethod)) ==
                ModelValidationState.Invalid ||
            !Enum.IsDefined(model.SelectedMethod))
        {
            if (ModelState.GetFieldValidationState(nameof(model.SelectedMethod)) !=
                ModelValidationState.Invalid)
            {
                ModelState.AddModelError(
                    nameof(model.SelectedMethod),
                    S["Please select a valid import method."]);
            }

            return View(nameof(Index), model);
        }

        if (model.SelectedMethod == ImportMethod.Json)
        {
            if (string.IsNullOrWhiteSpace(model.Json) ||
                !model.Json.IsJson(JOptions.Document))
            {
                ModelState.AddModelError(
                    nameof(model.Json),
                    S["The recipe is written in an incorrect JSON format."]);

                return View(nameof(Index), model);
            }

            var jsonTempArchiveFolder =
                _tempDirectoryProvider.CreateTempSubdirectory();

            try
            {
                System.IO.File.WriteAllText(
                    Path.Combine(jsonTempArchiveFolder, "Recipe.json"),
                    model.Json);

                await _deploymentManager.ImportDeploymentPackageAsync(
                    new PhysicalFileProvider(jsonTempArchiveFolder));

                await _notifier.SuccessAsync(
                    H["Recipe imported successfully!"]);
            }
            catch (RecipeExecutionException e)
            {
                _logger.LogError(
                    e,
                    "Unable to import a recipe from JSON input.");

                ModelState.AddModelError(
                    nameof(model.Json),
                    string.Join(' ', e.StepResult.Errors));

                return View(nameof(Index), model);
            }
            catch (Exception e)
            {
                _logger.LogError(
                    e,
                    "Unable to import a recipe from JSON input.");

                await _notifier.ErrorAsync(
                    H["Unexpected error occurred while importing the recipe."]);
            }
            finally
            {
                DeleteTemporaryDirectory(jsonTempArchiveFolder);
            }

            return RedirectToAction(nameof(Index));
        }

        if (importedPackage == null || importedPackage.Length == 0)
        {
            ModelState.AddModelError(
                nameof(importedPackage),
                S["Please add a file to import."]);

            return View(nameof(Index), model);
        }

        var extension = Path.GetExtension(importedPackage.FileName);

        if (!string.Equals(extension, ".zip", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(extension, ".json", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(
                nameof(importedPackage),
                S["Only zip or json files are supported."]);

            return View(nameof(Index), model);
        }

        var tempArchiveName = _tempDirectoryProvider.GetTempFileName(extension);
        var tempArchiveFolder = _tempDirectoryProvider.GetTempFileName();

        try
        {
            await using var uploadedStream = importedPackage.OpenReadStream();

            await using var fileCreatingResult =
                await _fileCreationService.CreateAsync(
                    new FileCreatingContext(
                        importedPackage.FileName,
                        importedPackage.Length,
                        importedPackage.ContentType),
                    uploadedStream,
                    HttpContext.RequestAborted);

            if (!fileCreatingResult.Succeeded)
            {
#pragma warning disable OCLOC104 // The error message comes from the file creation service, which localizes it.
                ModelState.AddModelError(
                    nameof(importedPackage),
                    fileCreatingResult.ErrorMessage ??
                    S[$"The uploaded file '{importedPackage.FileName}' was rejected."].Value);
#pragma warning restore OCLOC104

                return View(nameof(Index), model);
            }

            await using (var stream = new FileStream(
                tempArchiveName,
                FileMode.Create))
            {
                await fileCreatingResult.Stream.CopyToAsync(
                    stream,
                    HttpContext.RequestAborted);
            }

            if (string.Equals(
                extension,
                ".zip",
                StringComparison.OrdinalIgnoreCase))
            {
                ZipFile.ExtractToDirectory(
                    tempArchiveName,
                    tempArchiveFolder);
            }
            else
            {
                var json = await System.IO.File.ReadAllTextAsync(
                    tempArchiveName,
                    HttpContext.RequestAborted);

                if (!json.IsJson(JOptions.Document))
                {
                    ModelState.AddModelError(
                        nameof(importedPackage),
                        S["The recipe is written in an incorrect JSON format."]);

                    return View(nameof(Index), model);
                }

                Directory.CreateDirectory(tempArchiveFolder);

                System.IO.File.Move(
                    tempArchiveName,
                    Path.Combine(tempArchiveFolder, "Recipe.json"));
            }

            await _deploymentManager.ImportDeploymentPackageAsync(
                new PhysicalFileProvider(tempArchiveFolder));

            await _notifier.SuccessAsync(
                H["Deployment package imported."]);
        }
        catch (RecipeExecutionException e)
        {
            _logger.LogError(
                e,
                "Unable to import a deployment package.");

            await _notifier.ErrorAsync(
                H["The import failed with the following errors: {0}",
                    string.Join(' ', e.StepResult.Errors)]);
        }
        catch (Exception e)
        {
            _logger.LogError(
                e,
                "Unable to import a deployment package.");

            await _notifier.ErrorAsync(
                H["Unexpected error occurred while importing the deployment package."]);
        }
        finally
        {
            try
            {
                if (System.IO.File.Exists(tempArchiveName))
                {
                    System.IO.File.Delete(tempArchiveName);
                }
            }
            catch (Exception e)
            {
                _logger.LogWarning(
                    e,
                    "Unable to delete temporary archive {Archive}.",
                    tempArchiveName);
            }

            DeleteTemporaryDirectory(tempArchiveFolder);
        }

        return RedirectToAction(nameof(Index));
    }

    // Preserve bookmarks and links to the previous JSON import page.
    [HttpGet]
    public IActionResult Json()
        => RedirectToAction(nameof(Index));

    private void DeleteTemporaryDirectory(string directory)
    {
        try
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
        catch (Exception e)
        {
            _logger.LogWarning(
                e,
                "Unable to delete temporary directory {Directory}.",
                directory);
        }
    }
}
