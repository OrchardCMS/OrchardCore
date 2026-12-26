using System.Text.Encodings.Web;
using Fluid.Values;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using OrchardCore.ContentManagement.Display.ContentDisplay;
using OrchardCore.ContentManagement.Display.Models;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Infrastructure.Html;
using OrchardCore.Liquid;
using OrchardCore.Markdown.Models;
using OrchardCore.Markdown.Services;
using OrchardCore.Markdown.Settings;
using OrchardCore.Markdown.ViewModels;
using OrchardCore.Mvc.ModelBinding;
using OrchardCore.Shortcodes.Services;
using Shortcodes;

namespace OrchardCore.Markdown.Drivers;

public sealed class MarkdownBodyPartDisplayDriver : ContentPartDisplayDriver<MarkdownBodyPart>
{
    private readonly ILiquidTemplateManager _liquidTemplateManager;
    private readonly HtmlEncoder _htmlEncoder;
    private readonly IHtmlSanitizerService _htmlSanitizerService;
    private readonly IShortcodeService _shortcodeService;
    private readonly IMarkdownService _markdownService;
    private readonly IAuthorizationService _authorizationService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    internal readonly IStringLocalizer S;

    /// <summary>
    /// Initializes a new instance of the <see cref="MarkdownBodyPartDisplayDriver"/> class.
    /// </summary>
    /// <remarks>
    /// Kept for compatibility with 3.0.1. The missing services are resolved from the current shell scope.
    /// </remarks>
    public MarkdownBodyPartDisplayDriver(
        ILiquidTemplateManager liquidTemplateManager,
        HtmlEncoder htmlEncoder,
        IHtmlSanitizerService htmlSanitizerService,
        IShortcodeService shortcodeService,
        IMarkdownService markdownService,
        IStringLocalizer<MarkdownBodyPartDisplayDriver> localizer)
        : this(
            liquidTemplateManager,
            htmlEncoder,
            htmlSanitizerService,
            shortcodeService,
            markdownService,
            ShellScope.Services?.GetRequiredService<IAuthorizationService>(),
            ShellScope.Services?.GetRequiredService<IHttpContextAccessor>(),
            localizer)
    {
    }

    [ActivatorUtilitiesConstructor]
    public MarkdownBodyPartDisplayDriver(ILiquidTemplateManager liquidTemplateManager,
        HtmlEncoder htmlEncoder,
        IHtmlSanitizerService htmlSanitizerService,
        IShortcodeService shortcodeService,
        IMarkdownService markdownService,
        IAuthorizationService authorizationService,
        IHttpContextAccessor httpContextAccessor,
        IStringLocalizer<MarkdownBodyPartDisplayDriver> localizer)
    {
        _liquidTemplateManager = liquidTemplateManager;
        _htmlEncoder = htmlEncoder;
        _htmlSanitizerService = htmlSanitizerService;
        _shortcodeService = shortcodeService;
        _markdownService = markdownService;
        _authorizationService = authorizationService;
        _httpContextAccessor = httpContextAccessor;
        S = localizer;
    }

    public override IDisplayResult Display(MarkdownBodyPart markdownBodyPart, BuildPartDisplayContext context)
    {
        return Initialize<MarkdownBodyPartViewModel>(GetDisplayShapeType(context), m => BuildViewModel(m, markdownBodyPart, context))
            .Location(OrchardCoreConstants.DisplayType.Detail, "Content")
            .Location(OrchardCoreConstants.DisplayType.Summary, "Content");
    }

    public override async Task<IDisplayResult> EditAsync(MarkdownBodyPart markdownBodyPart, BuildPartEditorContext context)
    {
        var settings = context.TypePartDefinition.GetSettings<MarkdownBodyPartSettings>();

        if (settings.RenderLiquid && !await CanManageLiquidTemplatesAsync())
        {
            return null;
        }

        return Initialize<MarkdownBodyPartViewModel>(GetEditorShapeType(context), model =>
        {
            model.Markdown = markdownBodyPart.Markdown;
            model.ContentItem = markdownBodyPart.ContentItem;
            model.MarkdownBodyPart = markdownBodyPart;
            model.TypePartDefinition = context.TypePartDefinition;
        });
    }

    public override async Task<IDisplayResult> UpdateAsync(MarkdownBodyPart model, UpdatePartEditorContext context)
    {
        var viewModel = new MarkdownBodyPartViewModel();
        var settings = context.TypePartDefinition.GetSettings<MarkdownBodyPartSettings>();

        if (settings.RenderLiquid && !await CanManageLiquidTemplatesAsync())
        {
            context.Updater.ModelState.AddModelError(
                Prefix,
                S["You do not have permission to edit Liquid templates."]);

            return null;
        }

        await context.Updater.TryUpdateModelAsync(viewModel, Prefix, vm => vm.Markdown);

        if (settings.RenderLiquid
            && !string.IsNullOrEmpty(viewModel.Markdown)
            && !_liquidTemplateManager.Validate(viewModel.Markdown, out var errors))
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(viewModel.Markdown),
                S["{0} contains invalid Liquid expression: {1}",
                    context.TypePartDefinition.DisplayName(),
                    string.Join(" ", errors)]);
        }
        else
        {
            model.Markdown = viewModel.Markdown;
        }

        return await EditAsync(model, context);
    }

    private async ValueTask BuildViewModel(MarkdownBodyPartViewModel model, MarkdownBodyPart markdownBodyPart, BuildPartDisplayContext context)
    {
        model.Markdown = markdownBodyPart.Markdown;
        model.MarkdownBodyPart = markdownBodyPart;
        model.ContentItem = markdownBodyPart.ContentItem;

        var settings = context.TypePartDefinition.GetSettings<MarkdownBodyPartSettings>();

        if (settings.RenderLiquid)
        {
            model.Markdown = await _liquidTemplateManager.RenderStringAsync(model.Markdown, _htmlEncoder, model,
                new Dictionary<string, FluidValue>() { ["ContentItem"] = new ObjectValue(model.ContentItem) });
        }

        // The default Markdown option is to entity escape html so filters must be run after the markdown has been
        // processed.
        model.Html = _markdownService.ToHtml(model.Markdown ?? "");

        model.Html = await _shortcodeService.ProcessAsync(model.Html,
            new Context
            {
                ["ContentItem"] = markdownBodyPart.ContentItem,
                ["TypePartDefinition"] = context.TypePartDefinition,
            });

        if (settings.SanitizeHtml)
        {
            model.Html = _htmlSanitizerService.Sanitize(model.Html ?? "");
        }
    }

    private Task<bool> CanManageLiquidTemplatesAsync() =>
        _authorizationService.AuthorizeAsync(
            _httpContextAccessor.HttpContext?.User,
            Permissions.ManageLiquidTemplates);
}
