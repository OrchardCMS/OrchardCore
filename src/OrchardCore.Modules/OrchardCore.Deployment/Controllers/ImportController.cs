using System.IO.Compression;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.Admin;
using OrchardCore.Deployment.Jobs;
using OrchardCore.Deployment.Services;
using OrchardCore.Deployment.ViewModels;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.FileStorage;
using OrchardCore.Jobs;
using OrchardCore.Jobs.Models;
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
    private readonly IEnumerable<IJobManager> _jobManagers;
    private readonly JobOptions _jobOptions;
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
        IEnumerable<IJobManager> jobManagers,
        IOptions<JobOptions> jobOptions,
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

        // The Jobs feature is optional: without it, no job manager is registered.
        _jobManagers = jobManagers;
        _jobOptions = jobOptions.Value;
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
            nameof(model.ImportedPackage),
            Path.GetFileName(model.ImportedPackage.FileName)) is { Succeeded: true } result)
        {
            if (result.Run is { } run)
            {
                await _notifier.SuccessAsync(H["The deployment package is imported in the background. <a href=\"{0}\">View its run</a>.", Url.Action("Details", "JobRun", new { area = "OrchardCore.Jobs", runId = run.RunId })]);
            }
            else
            {
                await _notifier.SuccessAsync(H["Deployment package imported."]);
            }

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
            nameof(model.Json),
            jobTitle: null) is { Succeeded: true } result)
        {
            if (result.Run is { } run)
            {
                await _notifier.SuccessAsync(H["The recipe is imported in the background. <a href=\"{0}\">View its run</a>.", Url.Action("Details", "JobRun", new { area = "OrchardCore.Jobs", runId = run.RunId })]);
            }
            else
            {
                await _notifier.SuccessAsync(H["Recipe imported successfully!"]);
            }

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

    private async Task<(bool Succeeded, JobRun Run)> ExecuteImportAsync(Func<string, Task<bool>> prepareFolderAsync, string errorKey, string jobTitle)
    {
        var tempArchiveFolder = _tempDirectoryProvider.CreateTempSubdirectory();
        var queued = false;

        try
        {
            if (!await prepareFolderAsync(tempArchiveFolder))
            {
                return (false, null);
            }

            // With the Jobs feature, the package is imported in the background: a large package doesn't make the
            // request wait, and its run tells how it went.
            if (await QueueImportAsync(tempArchiveFolder, jobTitle) is { } run)
            {
                // The run deletes the files of the package when it ends.
                queued = true;

                return (true, run);
            }

            using var fileProvider = new PhysicalFileProvider(tempArchiveFolder);
            await _deploymentManager.ImportDeploymentPackageAsync(fileProvider);

            return (true, null);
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
            if (!queued && Directory.Exists(tempArchiveFolder))
            {
                Directory.Delete(tempArchiveFolder, true);
            }
        }

        return (false, null);
    }

    // Queues the import of a package as a job when the Jobs feature is enabled, executed by this server, which holds
    // its files, as the user who imports it. Returns the run, or null without the Jobs feature.
    private async Task<JobRun> QueueImportAsync(string folder, string title)
    {
        if (_jobManagers.LastOrDefault() is not { } jobManager || _jobOptions.Find(DeploymentImportJob.Name) is null)
        {
            return null;
        }

        return await jobManager.EnqueueAsync<DeploymentImportJob>(new DeploymentImportJobParameters { Folder = folder }, request =>
        {
            request.Title = title;
            request.Trigger = JobTriggers.Manual;
            request.RequireCurrentNode = true;

            // As in the request, the package is imported by the user who uploaded it.
            request.RunAsUser = true;
        });
    }
}
