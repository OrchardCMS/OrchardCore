using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentTypes.Editors;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Markdown.Models;
using OrchardCore.Markdown.ViewModels;
using OrchardCore.Liquid;

namespace OrchardCore.Markdown.Settings;

public sealed class MarkdownBodyPartSettingsDisplayDriver : ContentTypePartDefinitionDisplayDriver<MarkdownBodyPart>
{
    private readonly IAuthorizationService _authorizationService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    internal readonly IStringLocalizer S;

    /// <summary>
    /// Initializes a new instance of the <see cref="MarkdownBodyPartSettingsDisplayDriver"/> class.
    /// </summary>
    /// <remarks>
    /// Kept for compatibility with 3.0.1. The missing services are resolved from the current shell scope.
    /// </remarks>
    public MarkdownBodyPartSettingsDisplayDriver()
        : this(
            ShellScope.Services?.GetRequiredService<IAuthorizationService>(),
            ShellScope.Services?.GetRequiredService<IHttpContextAccessor>(),
            ShellScope.Services?.GetRequiredService<IStringLocalizer<MarkdownBodyPartSettingsDisplayDriver>>())
    {
    }

    [ActivatorUtilitiesConstructor]
    public MarkdownBodyPartSettingsDisplayDriver(
        IAuthorizationService authorizationService,
        IHttpContextAccessor httpContextAccessor,
        IStringLocalizer<MarkdownBodyPartSettingsDisplayDriver> localizer)
    {
        _authorizationService = authorizationService;
        _httpContextAccessor = httpContextAccessor;
        S = localizer;
    }

    public override async Task<IDisplayResult> EditAsync(ContentTypePartDefinition contentTypePartDefinition, BuildEditorContext context)
    {
        var canManageLiquidTemplates = await CanManageLiquidTemplatesAsync();

        return Initialize<MarkdownBodyPartSettingsViewModel>("MarkdownBodyPartSettings_Edit", model =>
        {
            var settings = contentTypePartDefinition.GetSettings<MarkdownBodyPartSettings>();

            model.SanitizeHtml = settings.SanitizeHtml;
            model.RenderLiquid = settings.RenderLiquid;
            model.CanManageLiquidTemplates = canManageLiquidTemplates;
        }).Location("Content:20");
    }

    public override async Task<IDisplayResult> UpdateAsync(ContentTypePartDefinition contentTypePartDefinition, UpdateTypePartEditorContext context)
    {
        var model = new MarkdownBodyPartSettingsViewModel();
        var settings = contentTypePartDefinition.GetSettings<MarkdownBodyPartSettings>();
        var canManageLiquidTemplates = await CanManageLiquidTemplatesAsync();

        await context.Updater.TryUpdateModelAsync(model, Prefix, m => m.SanitizeHtml);

        settings.SanitizeHtml = model.SanitizeHtml;

        if (canManageLiquidTemplates)
        {
            await context.Updater.TryUpdateModelAsync(model, Prefix, m => m.RenderLiquid);
            settings.RenderLiquid = model.RenderLiquid;
        }
        else if (HasPostedRenderLiquid())
        {
            context.Updater.ModelState.AddModelError(
                Prefix,
                S["You do not have permission to enable Liquid templates."]);
        }

        context.Builder.WithSettings(settings);

        return await EditAsync(contentTypePartDefinition, context);
    }

    private Task<bool> CanManageLiquidTemplatesAsync() =>
        _authorizationService.AuthorizeAsync(
            _httpContextAccessor.HttpContext?.User,
            Permissions.ManageLiquidTemplates);

    private bool HasPostedRenderLiquid()
    {
        var fieldName = string.IsNullOrEmpty(Prefix)
            ? nameof(MarkdownBodyPartSettingsViewModel.RenderLiquid)
            : $"{Prefix}.{nameof(MarkdownBodyPartSettingsViewModel.RenderLiquid)}";

        return _httpContextAccessor.HttpContext?.Request.HasFormContentType == true &&
            _httpContextAccessor.HttpContext.Request.Form.ContainsKey(fieldName);
    }
}
