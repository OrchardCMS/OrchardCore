using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using OrchardCore.Autoroute;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display;
using OrchardCore.ContentPreview;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.Settings;
using OrchardCore.Templates.ViewModels;
using LiquidPermissions = OrchardCore.Liquid.Permissions;

namespace OrchardCore.Templates.Controllers;

public sealed class PreviewController : Controller
{
    private readonly IContentManager _contentManager;
    private readonly IContentHandleManager _contentHandleManager;
    private readonly IContentItemDisplayManager _contentItemDisplayManager;
    private readonly IAuthorizationService _authorizationService;
    private readonly ISiteService _siteService;
    private readonly IUpdateModelAccessor _updateModelAccessor;
    private readonly string _homeUrl;

    public PreviewController(
        IContentManager contentManager,
        IContentHandleManager contentHandleManager,
        IContentItemDisplayManager contentItemDisplayManager,
        IAuthorizationService authorizationService,
        ISiteService siteService,
        IUpdateModelAccessor updateModelAccessor,
        IHttpContextAccessor httpContextAccessor)
    {
        _contentManager = contentManager;
        _contentHandleManager = contentHandleManager;
        _contentItemDisplayManager = contentItemDisplayManager;
        _authorizationService = authorizationService;
        _siteService = siteService;
        _updateModelAccessor = updateModelAccessor;
        _homeUrl = httpContextAccessor.HttpContext.Request.PathBase.Add("/");
    }

    // The actions are authorized here rather than in each of them, so that the signature of 'Index()' stays the same as in 3.0.1.
    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!await IsAuthorizedAsync())
        {
            context.Result = this.ChallengeOrForbid();

            return;
        }

        await base.OnActionExecutionAsync(context, next);
    }

    public IActionResult Index()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Render()
    {
        // Mark request as a `Preview` request so that drivers / handlers or underlying services can be aware of an active preview mode.
        HttpContext.Features.Set(ContentPreviewFeature.Instance);

        var name = Request.Form["Name"];
        var content = Request.Form["Content"];

        if (!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(content))
        {
            HttpContext.Items["OrchardCore.PreviewTemplate"] = new TemplateViewModel { Name = name, Content = content };
        }

        var handle = Request.Form["Handle"].ToString();

        string contentItemId;

        if (string.IsNullOrEmpty(handle) || handle == _homeUrl)
        {
            var homeRoute = (await _siteService.GetSiteSettingsAsync()).HomeRoute;
            contentItemId = homeRoute["contentItemId"]?.ToString();
        }
        else
        {
            var index = handle.IndexOf(_homeUrl, StringComparison.Ordinal);

            handle = (index < 0 ? handle : handle[_homeUrl.Length..])
                .ToUriComponents(UriFormat.SafeUnescaped);

            contentItemId = await _contentHandleManager.GetContentItemIdAsync(AutorouteConstants.SlugPrefix + handle);
        }

        if (string.IsNullOrEmpty(contentItemId))
        {
            return NotFound();
        }

        var contentItem = await _contentManager.GetAsync(contentItemId, VersionOptions.Published);
        if (contentItem is null)
        {
            return NotFound();
        }

        var model = await _contentItemDisplayManager.BuildDisplayAsync(contentItem, _updateModelAccessor.ModelUpdater, OrchardCoreConstants.DisplayType.Detail);

        return View(model);
    }

    private async Task<bool> IsAuthorizedAsync() =>
        await _authorizationService.AuthorizeAsync(User, Permissions.ManageTemplates) &&
        await _authorizationService.AuthorizeAsync(User, LiquidPermissions.ManageLiquidTemplates);
}
