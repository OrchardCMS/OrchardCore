using System.Net.Mime;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.Extensions.Logging;
using OrchardCore.Admin;
using OrchardCore.Deployment.Services;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Mvc.Core.Utilities;
using OrchardCore.Mvc.Utilities;
using YesSql;

namespace OrchardCore.Deployment.Controllers;

[Admin("DeploymentPlan/ExportFile/{action}/{id?}", "DeploymentPlanExportFile{action}")]
public sealed class ExportFileController : Controller
{
    private readonly IDeploymentArchiveService _archives;
    private readonly IAuthorizationService _authorizationService;
    private readonly ISession _session;
    private readonly ILogger<ExportFileController> _logger;
    private readonly INotifier _notifier;
    private readonly IHtmlLocalizer<ExportFileController> H;

    /// <summary>Creates the admin download action with shared archive generation.</summary>
    public ExportFileController(
        IAuthorizationService authorizationService,
        ISession session,
        IDeploymentArchiveService archives,
        ILogger<ExportFileController> logger,
        INotifier notifier,
        IHtmlLocalizer<ExportFileController> htmlLocalizer)
    {
        _authorizationService = authorizationService;
        _archives = archives;
        _session = session;
        _logger = logger;
        _notifier = notifier;
        H = htmlLocalizer;
    }

    [HttpPost]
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

        var filename = deploymentPlan.Name.ToSafeName() + ".zip";

        try
        {
            var recipeDescriptor = DeploymentRecipeMetadata.Create(deploymentPlan);
            var archive = await _archives.CreateAsync(deploymentPlan, recipeDescriptor, HttpContext.RequestAborted);

            return new FileStreamResult(archive, MediaTypeNames.Application.Zip) { FileDownloadName = filename };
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
}
