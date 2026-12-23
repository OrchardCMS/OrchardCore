using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using OrchardCore.ContentFields.Drivers;
using OrchardCore.ContentFields.Handlers;
using OrchardCore.ContentFields.Settings;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.Deployment.Controllers;
using OrchardCore.Deployment.Services;
using OrchardCore.Deployment.Steps;
using OrchardCore.Environment.Shell;
using OrchardCore.Facebook.Widgets.Drivers;
using OrchardCore.Html.Drivers;
using OrchardCore.Html.Settings;
using OrchardCore.Infrastructure.Html;
using OrchardCore.Liquid;
using OrchardCore.Liquid.Drivers;
using OrchardCore.Liquid.Models;
using OrchardCore.Markdown.Drivers;
using OrchardCore.Markdown.Services;
using OrchardCore.Markdown.Settings;
using OrchardCore.Media;
using OrchardCore.Media.Services;
using OrchardCore.Menu.Handlers;
using OrchardCore.Settings;
using OrchardCore.Shortcodes.Services;
using OrchardCore.Templates.Settings;
using OrchardCore.Tenants.Workflows.Activities;
using OrchardCore.Tests.Apis.Context;
using OrchardCore.Workflows.Services;
using ISession = YesSql.ISession;
using LiquidPermissions = OrchardCore.Liquid.Permissions;
using TemplatePermissions = OrchardCore.Templates.Permissions;
using TemplatePreviewController = OrchardCore.Templates.Controllers.PreviewController;

namespace OrchardCore.Tests.Compatibility;

/// <summary>
/// Ensures that the public members of 3.0.1 that the service releases of 3.0 had to extend are still there, so that a module
/// compiled against 3.0.1 keeps working without being recompiled.
/// </summary>
public class ServiceReleaseCompatibilityTests
{
    public static TheoryData<Type, Type[]> Constructors => new()
    {
        { typeof(AttachedMediaFieldFileService), [typeof(IMediaFileStore), typeof(IHttpContextAccessor), typeof(IUserAssetFolderNameProvider)] },
        { typeof(CreateTenantTask), [typeof(IShellSettingsManager), typeof(IShellHost), typeof(IWorkflowExpressionEvaluator), typeof(IWorkflowScriptEvaluator), typeof(IStringLocalizer<CreateTenantTask>)] },
        { typeof(CustomFileDeploymentStepDriver), [] },
        { typeof(ExportFileController), [typeof(IAuthorizationService), typeof(ISession), typeof(IDeploymentManager)] },
        { typeof(FacebookPluginPartDisplayDriver), [typeof(IContentDefinitionManager), typeof(ILiquidTemplateManager), typeof(IStringLocalizer<FacebookPluginPartDisplayDriver>)] },
        { typeof(HtmlBodyPartDisplayDriver), [typeof(ILiquidTemplateManager), typeof(IHtmlSanitizerService), typeof(HtmlEncoder), typeof(IShortcodeService), typeof(IStringLocalizer<HtmlBodyPartDisplayDriver>)] },
        { typeof(HtmlBodyPartSettingsDisplayDriver), [] },
        { typeof(HtmlFieldDisplayDriver), [typeof(ILiquidTemplateManager), typeof(HtmlEncoder), typeof(IHtmlSanitizerService), typeof(IShortcodeService), typeof(IStringLocalizer<HtmlFieldDisplayDriver>)] },
        { typeof(HtmlFieldHandler), [typeof(IContentDefinitionManager), typeof(IHtmlSanitizerService)] },
        { typeof(HtmlFieldSettingsDriver), [] },
        { typeof(HtmlMenuItemPartHandler), [typeof(IContentDefinitionManager), typeof(IHtmlSanitizerService)] },
        { typeof(LiquidPartDisplayDriver), [typeof(ILiquidTemplateManager), typeof(IStringLocalizer<LiquidPartDisplayDriver>)] },
        { typeof(MarkdownBodyPartDisplayDriver), [typeof(ILiquidTemplateManager), typeof(HtmlEncoder), typeof(IHtmlSanitizerService), typeof(IShortcodeService), typeof(IMarkdownService), typeof(IStringLocalizer<MarkdownBodyPartDisplayDriver>)] },
        { typeof(MarkdownBodyPartSettingsDisplayDriver), [] },
        { typeof(MarkdownFieldDisplayDriver), [typeof(ILiquidTemplateManager), typeof(HtmlEncoder), typeof(IHtmlSanitizerService), typeof(IShortcodeService), typeof(IMarkdownService), typeof(IStringLocalizer<MarkdownFieldDisplayDriver>)] },
        { typeof(MarkdownFieldSettingsDriver), [] },
        { typeof(ResourceOptionsConfiguration), [typeof(ISiteService)] },
        { typeof(TemplateContentPartDefinitionDriver), [typeof(IStringLocalizer<TemplateContentPartDefinitionDriver>)] },
        { typeof(TemplateContentTypeDefinitionDriver), [typeof(IStringLocalizer<TemplateContentTypeDefinitionDriver>)] },
        { typeof(TemplateContentTypePartDefinitionDriver), [typeof(IStringLocalizer<TemplateContentTypePartDefinitionDriver>)] },
    };

    [Theory]
    [MemberData(nameof(Constructors))]
    public void Constructor_SignatureOf301_IsPublic(Type type, Type[] parameterTypes)
    {
        Assert.NotNull(type.GetConstructor(parameterTypes));
    }

    // MVC, the library of workflow activities, and modules create instances with 'ActivatorUtilities', which can't choose
    // between several constructors unless one of them is marked.
    [Theory]
    [MemberData(nameof(Constructors))]
    public void Constructor_SeveralConstructors_LongestOneIsPreferred(Type type, Type[] parameterTypes)
    {
        var constructors = type.GetConstructors();

        if (constructors.Length == 1)
        {
            return;
        }

        var preferred = Assert.Single(constructors, constructor => constructor.IsDefined(typeof(ActivatorUtilitiesConstructorAttribute), inherit: false));

        Assert.Equal(constructors.Max(constructor => constructor.GetParameters().Length), preferred.GetParameters().Length);
        Assert.True(preferred.GetParameters().Length > parameterTypes.Length);
    }

    [Fact]
    public void PreviewIndex_SignatureOf301_IsPublic()
    {
        Assert.Equal(typeof(IActionResult), typeof(TemplatePreviewController).GetMethod(nameof(TemplatePreviewController.Index), [])?.ReturnType);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CompatibilityConstructor_LiquidEditor_RequiresLiquidPermission(bool isAuthorized)
    {
        using var context = new SiteContext();
        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var key = Guid.NewGuid().ToString("n");

            SiteStartup.PermissionsContexts[key] = new PermissionsContext
            {
                UsePermissionsContext = true,
                AuthorizedPermissions = isAuthorized ? [LiquidPermissions.ManageLiquidTemplates] : [],
            };

            scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext.Request.Headers["PermissionsContext"] = key;

            var driver = new LiquidPartDisplayDriver(
                scope.ServiceProvider.GetRequiredService<ILiquidTemplateManager>(),
                scope.ServiceProvider.GetRequiredService<IStringLocalizer<LiquidPartDisplayDriver>>());

            var result = await driver.EditAsync(new LiquidPart(), null);

            Assert.Equal(isAuthorized, result is not null);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TemplatePreviewIndex_LiquidPermission_IsRequired(bool isAuthorized)
    {
        using var context = new SiteContext().WithPermissionsContext(CreateTemplatePermissionsContext(isAuthorized));
        await context.InitializeAsync();

        using var response = await context.Client.GetAsync("OrchardCore.Templates/Preview/Index", TestContext.Current.CancellationToken);

        Assert.Equal(isAuthorized, response.StatusCode == HttpStatusCode.OK);
    }

    // The authorization applies to every action of the controller, including 'Render()'.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TemplatePreviewActions_LiquidPermission_IsRequired(bool isAuthorized)
    {
        using var context = new SiteContext();
        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var key = Guid.NewGuid().ToString("n");

            SiteStartup.PermissionsContexts[key] = CreateTemplatePermissionsContext(isAuthorized);

            var httpContext = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext;
            httpContext.Request.Headers["PermissionsContext"] = key;

            using var controller = ActivatorUtilities.CreateInstance<TemplatePreviewController>(scope.ServiceProvider);
            controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

            var executingContext = new ActionExecutingContext(
                new ActionContext(httpContext, new RouteData(), new ActionDescriptor()),
                [],
                new Dictionary<string, object>(),
                controller);
            var isExecuted = false;

            await controller.OnActionExecutionAsync(executingContext, () =>
            {
                isExecuted = true;

                return Task.FromResult(new ActionExecutedContext(executingContext, [], controller));
            });

            Assert.Equal(isAuthorized, isExecuted);
            Assert.Equal(isAuthorized, executingContext.Result is null);
        });
    }

    private static PermissionsContext CreateTemplatePermissionsContext(bool canManageLiquidTemplates)
        => new()
        {
            UsePermissionsContext = true,
            AuthorizedPermissions = canManageLiquidTemplates
                ? [TemplatePermissions.ManageTemplates, LiquidPermissions.ManageLiquidTemplates]
                : [TemplatePermissions.ManageTemplates],
        };
}
