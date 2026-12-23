using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using OrchardCore.ContentManagement.Display.ContentDisplay;
using OrchardCore.ContentManagement.Display.Models;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Facebook.Widgets.Models;
using OrchardCore.Facebook.Widgets.Settings;
using OrchardCore.Facebook.Widgets.ViewModels;
using OrchardCore.Liquid;
using LiquidPermissions = OrchardCore.Liquid.Permissions;

namespace OrchardCore.Facebook.Widgets.Drivers;

public sealed class FacebookPluginPartDisplayDriver : ContentPartDisplayDriver<FacebookPluginPart>
{
    private readonly IContentDefinitionManager _contentDefinitionManager;
    private readonly ILiquidTemplateManager _liquidTemplateManager;
    private readonly IAuthorizationService _authorizationService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    internal readonly IStringLocalizer S;

    /// <summary>
    /// Initializes a new instance of the <see cref="FacebookPluginPartDisplayDriver"/> class.
    /// </summary>
    /// <remarks>
    /// Kept for compatibility with 3.0.1. The missing services are resolved from the current shell scope.
    /// </remarks>
    public FacebookPluginPartDisplayDriver(
        IContentDefinitionManager contentDefinitionManager,
        ILiquidTemplateManager liquidTemplateManager,
        IStringLocalizer<FacebookPluginPartDisplayDriver> localizer)
        : this(
            contentDefinitionManager,
            liquidTemplateManager,
            ShellScope.Services?.GetRequiredService<IAuthorizationService>(),
            ShellScope.Services?.GetRequiredService<IHttpContextAccessor>(),
            localizer)
    {
    }

    [ActivatorUtilitiesConstructor]
    public FacebookPluginPartDisplayDriver(
        IContentDefinitionManager contentDefinitionManager,
        ILiquidTemplateManager liquidTemplateManager,
        IAuthorizationService authorizationService,
        IHttpContextAccessor httpContextAccessor,
        IStringLocalizer<FacebookPluginPartDisplayDriver> localizer)
    {
        _contentDefinitionManager = contentDefinitionManager;
        _liquidTemplateManager = liquidTemplateManager;
        _authorizationService = authorizationService;
        _httpContextAccessor = httpContextAccessor;
        S = localizer;
    }

    public override IDisplayResult Display(FacebookPluginPart part, BuildPartDisplayContext context)
    {
        return Combine(
            Initialize<FacebookPluginPartViewModel>("FacebookPluginPart", async m => await BuildViewModelAsync(m, part))
                .Location(OrchardCoreConstants.DisplayType.Detail, "Content"),
            Initialize<FacebookPluginPartViewModel>("FacebookPluginPart_Summary", async m => await BuildViewModelAsync(m, part))
                .Location(OrchardCoreConstants.DisplayType.Summary, "Content")
        );
    }

    private async Task BuildViewModelAsync(FacebookPluginPartViewModel model, FacebookPluginPart part)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(part);

        model.FacebookPluginPart = part;
        model.Settings = await GetFacebookPluginPartSettingsAsync(part);
        model.Liquid = part.Liquid;
        model.ContentItem = part.ContentItem;
    }

    public override async Task<IDisplayResult> EditAsync(FacebookPluginPart part, BuildPartEditorContext context)
    {
        if (!await CanManageLiquidTemplatesAsync())
        {
            return null;
        }

        return Initialize<FacebookPluginPartViewModel>("FacebookPluginPart_Edit", async model =>
        {
            model.Settings = await GetFacebookPluginPartSettingsAsync(part);
            model.FacebookPluginPart = part;
            model.Liquid = string.IsNullOrWhiteSpace(part.Liquid) ? model.Settings.Liquid : part.Liquid;
        });
    }

    private async Task<FacebookPluginPartSettings> GetFacebookPluginPartSettingsAsync(FacebookPluginPart part)
    {
        ArgumentNullException.ThrowIfNull(part);

        var contentTypeDefinition = await _contentDefinitionManager.GetTypeDefinitionAsync(part.ContentItem.ContentType);
        var contentTypePartDefinition = contentTypeDefinition.Parts.FirstOrDefault(x => string.Equals(x.PartDefinition.Name, nameof(FacebookPluginPart), StringComparison.Ordinal));
        return contentTypePartDefinition.GetSettings<FacebookPluginPartSettings>();
    }

    public override async Task<IDisplayResult> UpdateAsync(FacebookPluginPart model, UpdatePartEditorContext context)
    {
        if (!await CanManageLiquidTemplatesAsync())
        {
            context.Updater.ModelState.AddModelError(
                Prefix,
                S["You do not have permission to edit Liquid templates."]);

            return null;
        }

        var viewModel = new FacebookPluginPartViewModel();

        await context.Updater.TryUpdateModelAsync(viewModel, Prefix, t => t.Liquid);

        if (!string.IsNullOrEmpty(viewModel.Liquid) && !_liquidTemplateManager.Validate(viewModel.Liquid, out var errors))
        {
            context.Updater.ModelState.AddModelError(nameof(model.Liquid), S["The FaceBook Body doesn't contain a valid Liquid expression. Details: {0}", string.Join(" ", errors)]);
        }
        else
        {
            model.Liquid = viewModel.Liquid;
        }

        return await EditAsync(model, context);
    }

    private Task<bool> CanManageLiquidTemplatesAsync() =>
        _authorizationService.AuthorizeAsync(
            _httpContextAccessor.HttpContext?.User,
            LiquidPermissions.ManageLiquidTemplates);
}
