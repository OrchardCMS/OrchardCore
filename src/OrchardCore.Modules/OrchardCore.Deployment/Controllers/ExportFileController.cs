using System.IO.Compression;
using System.Net.Mime;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using OrchardCore.Admin;
using OrchardCore.Deployment.Core.Mvc;
using OrchardCore.Deployment.Core.Services;
using OrchardCore.Deployment.Services;
using OrchardCore.Deployment.Steps;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Mvc.Core.Utilities;
using OrchardCore.Mvc.Utilities;
using OrchardCore.Recipes.Models;
using YesSql;

namespace OrchardCore.Deployment.Controllers;

[Admin("DeploymentPlan/ExportFile/{action}/{id?}", "DeploymentPlanExportFile{action}")]
public sealed class ExportFileController : Controller
{
    private readonly IDeploymentManager _deploymentManager;
    private readonly IAuthorizationService _authorizationService;
    private readonly ISession _session;
    private readonly ILogger<ExportFileController> _logger;
    private readonly INotifier _notifier;
    private readonly IHtmlLocalizer<ExportFileController> H;

    /// <summary>
    /// Initializes a new instance of the <see cref="ExportFileController"/> class.
    /// </summary>
    /// <remarks>
    /// Kept for compatibility with 3.0.1. The missing services are resolved from the current shell scope.
    /// </remarks>
    public ExportFileController(
        IAuthorizationService authorizationService,
        ISession session,
        IDeploymentManager deploymentManager)
        : this(
            authorizationService,
            session,
            deploymentManager,
            ShellScope.Services?.GetService<ILogger<ExportFileController>>() ?? NullLogger<ExportFileController>.Instance,
            ShellScope.Services?.GetRequiredService<INotifier>(),
            ShellScope.Services?.GetRequiredService<IHtmlLocalizer<ExportFileController>>())
    {
    }

    [ActivatorUtilitiesConstructor]
    public ExportFileController(
        IAuthorizationService authorizationService,
        ISession session,
        IDeploymentManager deploymentManager,
        ILogger<ExportFileController> logger,
        INotifier notifier,
        IHtmlLocalizer<ExportFileController> htmlLocalizer)
    {
        _authorizationService = authorizationService;
        _deploymentManager = deploymentManager;
        _session = session;
        _logger = logger;
        _notifier = notifier;
        H = htmlLocalizer;
    }

    [HttpPost]
    [DeleteFileResultFilter]
    public async Task<IActionResult> Execute(long id)
    {
        if (!await _authorizationService.AuthorizeAsync(User, DeploymentPermissions.Export))
        {
            return Forbid();
        }

        var deploymentPlan = await _session.GetAsync<DeploymentPlan>(id);

        if (deploymentPlan == null)
        {
            return NotFound();
        }

        string archiveFileName;
        var filename = deploymentPlan.Name.ToSafeName() + ".zip";

        using (var fileBuilder = new TemporaryFileBuilder())
        {
            archiveFileName = fileBuilder.Folder + ".zip";

            var recipeDescriptor = new RecipeDescriptor();
            var recipeFileDeploymentStep = deploymentPlan.DeploymentSteps.FirstOrDefault(ds => ds.Name == nameof(RecipeFileDeploymentStep)) as RecipeFileDeploymentStep;

            if (recipeFileDeploymentStep != null)
            {
                recipeDescriptor.Name = recipeFileDeploymentStep.RecipeName;
                recipeDescriptor.DisplayName = recipeFileDeploymentStep.DisplayName;
                recipeDescriptor.Description = recipeFileDeploymentStep.Description;
                recipeDescriptor.Author = recipeFileDeploymentStep.Author;
                recipeDescriptor.WebSite = recipeFileDeploymentStep.WebSite;
                recipeDescriptor.Version = recipeFileDeploymentStep.Version;
                recipeDescriptor.IsSetupRecipe = recipeFileDeploymentStep.IsSetupRecipe;
                recipeDescriptor.Categories = (recipeFileDeploymentStep.Categories ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries);
                recipeDescriptor.Tags = (recipeFileDeploymentStep.Tags ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries);
            }

            var deploymentPlanResult = new DeploymentPlanResult(fileBuilder, recipeDescriptor);

            try
            {
                await _deploymentManager.ExecuteDeploymentPlanAsync(deploymentPlan, deploymentPlanResult);
                ZipFile.CreateFromDirectory(fileBuilder.Folder, archiveFileName);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "An error occurred while trying execute deployment plan and save it to file.");
                await _notifier.ErrorAsync(
                    H["An error has occurred while exporting to file. Please try again or check the application logs."]);
                return RedirectToAction(
                    nameof(DeploymentPlanController.Display),
                    typeof(DeploymentPlanController).ControllerName(),
                    new { id });
            }
        }

        return new PhysicalFileResult(archiveFileName, MediaTypeNames.Application.Zip) { FileDownloadName = filename };
    }
}
