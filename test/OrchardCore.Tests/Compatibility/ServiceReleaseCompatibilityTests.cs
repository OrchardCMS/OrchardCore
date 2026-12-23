using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using OrchardCore.ContentFields.Drivers;
using OrchardCore.ContentFields.Handlers;
using OrchardCore.ContentFields.Settings;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.Contents;
using OrchardCore.Deployment.Controllers;
using OrchardCore.Deployment.Services;
using OrchardCore.Deployment.Steps;
using OrchardCore.Elasticsearch;
using OrchardCore.Elasticsearch.ViewModels;
using OrchardCore.Environment.Shell;
using OrchardCore.Extensions;
using OrchardCore.Facebook.Widgets.Drivers;
using OrchardCore.Html.Drivers;
using OrchardCore.Html.Settings;
using OrchardCore.Indexing;
using OrchardCore.Indexing.Core;
using OrchardCore.Indexing.Models;
using OrchardCore.Infrastructure.Entities;
using OrchardCore.Infrastructure.Html;
using OrchardCore.Json;
using OrchardCore.Liquid;
using OrchardCore.Liquid.Drivers;
using OrchardCore.Liquid.Models;
using OrchardCore.Localization;
using OrchardCore.Lucene;
using OrchardCore.Lucene.Controllers;
using OrchardCore.Lucene.Core.Handlers;
using OrchardCore.Lucene.Models;
using OrchardCore.Markdown.Drivers;
using OrchardCore.Markdown.Services;
using OrchardCore.Markdown.Settings;
using OrchardCore.Media;
using OrchardCore.Media.Services;
using OrchardCore.Menu.Handlers;
using OrchardCore.Queries;
using OrchardCore.Recipes;
using OrchardCore.Recipes.Models;
using OrchardCore.Recipes.Services;
using OrchardCore.Security.Permissions;
using OrchardCore.Settings;
using OrchardCore.Shortcodes.Services;
using OrchardCore.Sitemaps.Models;
using OrchardCore.Sitemaps.Recipes;
using OrchardCore.Sitemaps.Services;
using OrchardCore.Templates.Settings;
using OrchardCore.Tenants.Workflows.Activities;
using OrchardCore.Tests.Apis.Context;
using OrchardCore.Tests.Apis.Lucene;
using OrchardCore.Workflows.Services;
using OrchardCore.Workflows.UserTasks.Activities;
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
        { typeof(ElasticsearchApiController), [typeof(IAuthorizationService), typeof(IQueryManager)] },
        { typeof(ExportFileController), [typeof(IAuthorizationService), typeof(ISession), typeof(IDeploymentManager)] },
        { typeof(FacebookPluginPartDisplayDriver), [typeof(IContentDefinitionManager), typeof(ILiquidTemplateManager), typeof(IStringLocalizer<FacebookPluginPartDisplayDriver>)] },
        { typeof(HtmlBodyPartDisplayDriver), [typeof(ILiquidTemplateManager), typeof(IHtmlSanitizerService), typeof(HtmlEncoder), typeof(IShortcodeService), typeof(IStringLocalizer<HtmlBodyPartDisplayDriver>)] },
        { typeof(HtmlBodyPartSettingsDisplayDriver), [] },
        { typeof(HtmlFieldDisplayDriver), [typeof(ILiquidTemplateManager), typeof(HtmlEncoder), typeof(IHtmlSanitizerService), typeof(IShortcodeService), typeof(IStringLocalizer<HtmlFieldDisplayDriver>)] },
        { typeof(HtmlFieldHandler), [typeof(IContentDefinitionManager), typeof(IHtmlSanitizerService)] },
        { typeof(HtmlFieldSettingsDriver), [] },
        { typeof(HtmlMenuItemPartHandler), [typeof(IContentDefinitionManager), typeof(IHtmlSanitizerService)] },
        { typeof(LiquidPartDisplayDriver), [typeof(ILiquidTemplateManager), typeof(IStringLocalizer<LiquidPartDisplayDriver>)] },
        { typeof(LuceneApiController), [typeof(IAuthorizationService), typeof(IQueryManager)] },
        { typeof(LuceneIndexProfileHandler), [] },
        { typeof(MarkdownBodyPartDisplayDriver), [typeof(ILiquidTemplateManager), typeof(HtmlEncoder), typeof(IHtmlSanitizerService), typeof(IShortcodeService), typeof(IMarkdownService), typeof(IStringLocalizer<MarkdownBodyPartDisplayDriver>)] },
        { typeof(MarkdownBodyPartSettingsDisplayDriver), [] },
        { typeof(MarkdownFieldDisplayDriver), [typeof(ILiquidTemplateManager), typeof(HtmlEncoder), typeof(IHtmlSanitizerService), typeof(IShortcodeService), typeof(IMarkdownService), typeof(IStringLocalizer<MarkdownFieldDisplayDriver>)] },
        { typeof(MarkdownFieldSettingsDriver), [] },
        { typeof(ResourceOptionsConfiguration), [typeof(ISiteService)] },
        { typeof(SitemapsStep), [typeof(ISitemapManager), typeof(IOptions<DocumentJsonSerializerOptions>)] },
        { typeof(TemplateContentPartDefinitionDriver), [typeof(IStringLocalizer<TemplateContentPartDefinitionDriver>)] },
        { typeof(TemplateContentTypeDefinitionDriver), [typeof(IStringLocalizer<TemplateContentTypeDefinitionDriver>)] },
        { typeof(TemplateContentTypePartDefinitionDriver), [typeof(IStringLocalizer<TemplateContentTypePartDefinitionDriver>)] },
        { typeof(UserTaskEvent), [typeof(IStringLocalizer<UserTaskEvent>)] },
    };

    // The warning of an obsolete member fails the build of the modules that treat warnings as errors.
    [Theory]
    [MemberData(nameof(Constructors))]
    public void Constructor_SignatureOf301_IsPublicAndNotObsolete(Type type, Type[] parameterTypes)
    {
        var constructor = type.GetConstructor(parameterTypes);

        Assert.NotNull(constructor);
        Assert.False(constructor.IsDefined(typeof(ObsoleteAttribute), inherit: false));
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

    [Fact]
    public void CopyFilesAsync_SignatureOf301_IsNotObsolete()
    {
        var method = typeof(AttachedMediaFieldFileService).GetMethod(nameof(AttachedMediaFieldFileService.CopyFilesAsync), [typeof(string[]), typeof(ContentItem)]);

        Assert.NotNull(method);
        Assert.False(method.IsDefined(typeof(ObsoleteAttribute), inherit: false));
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

    // The container ignores 'ActivatorUtilitiesConstructorAttribute' and uses the longest constructor it can satisfy. The
    // compatibility constructor has no localizer outside of a shell scope, so it couldn't report the error.
    [Fact]
    public async Task LuceneIndexProfileHandler_ResolvedFromContainer_UsesLongestConstructor()
    {
        await using var services = CreateServiceCollection()
            .AddIndexProfileHandler<LuceneIndexProfileHandler>()
            .BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();

        var handler = Assert.IsType<LuceneIndexProfileHandler>(scope.ServiceProvider.GetRequiredService<IIndexProfileHandler>());

        await AssertLuceneIndexNameIsValidatedAsync(handler);
    }

    [Fact]
    public async Task SitemapsStep_ResolvedFromContainer_UsesLongestConstructor()
    {
        var sitemapManager = new Mock<ISitemapManager>();

        await using var services = CreateServiceCollection()
            .AddSingleton(sitemapManager.Object)
            .AddRecipeExecutionStep<SitemapsStep>()
            .BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();

        var step = Assert.IsType<SitemapsStep>(scope.ServiceProvider.GetRequiredService<IRecipeStepHandler>());

        await AssertSitemapNameIsValidatedAsync(step, sitemapManager);
    }

    [Fact]
    public async Task CompatibilityConstructor_IndexAndSitemapNames_AreValidated()
    {
        using var context = new SiteContext();
        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            await AssertLuceneIndexNameIsValidatedAsync(new LuceneIndexProfileHandler());

            await using var services = CreateServiceCollection().BuildServiceProvider();
            var sitemapManager = new Mock<ISitemapManager>();
            var step = new SitemapsStep(sitemapManager.Object, services.GetRequiredService<IOptions<DocumentJsonSerializerOptions>>());

            await AssertSitemapNameIsValidatedAsync(step, sitemapManager);
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public Task LuceneApi_EveryConstructor_AuthorizesIndexAndContentItems(bool canQueryIndex, bool canViewContent)
    {
        return AssertSearchApiIsAuthorizedAsync(
            LuceneConstants.ProviderName,
            LuceneSearchPermissions.QueryLuceneApi,
            canQueryIndex,
            canViewContent,
            (authorizationService, queryManager) => new LuceneApiController(authorizationService, queryManager),
            (controller, indexName) => controller.Content(new LuceneQueryModel { IndexName = indexName }),
            (controller, indexName) => controller.ContentPost(new LuceneQueryModel { IndexName = indexName }),
            (controller, indexName) => controller.Documents(new LuceneQueryModel { IndexName = indexName }),
            (controller, indexName) => controller.DocumentsPost(new LuceneQueryModel { IndexName = indexName }));
    }

    // The query manager is mocked, so this doesn't need an Elasticsearch server.
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public Task ElasticsearchApi_EveryConstructor_AuthorizesIndexAndContentItems(bool canQueryIndex, bool canViewContent)
    {
        return AssertSearchApiIsAuthorizedAsync(
            ElasticsearchConstants.ProviderName,
            ElasticsearchPermissions.QueryElasticApi,
            canQueryIndex,
            canViewContent,
            (authorizationService, queryManager) => new ElasticsearchApiController(authorizationService, queryManager),
            (controller, indexName) => controller.Content(new ElasticApiQueryViewModel { IndexName = indexName }),
            (controller, indexName) => controller.ContentPost(new ElasticApiQueryViewModel { IndexName = indexName }),
            (controller, indexName) => controller.Documents(new ElasticApiQueryViewModel { IndexName = indexName }),
            (controller, indexName) => controller.DocumentsPost(new ElasticApiQueryViewModel { IndexName = indexName }));
    }

    private static async Task AssertSearchApiIsAuthorizedAsync<TController>(
        string providerName,
        Permission queryApiPermission,
        bool canQueryIndex,
        bool canViewContent,
        Func<IAuthorizationService, IQueryManager, TController> createWithCompatibilityConstructor,
        Func<TController, string, Task<IActionResult>> content,
        Func<TController, string, Task<IActionResult>> contentPost,
        Func<TController, string, Task<IActionResult>> documents,
        Func<TController, string, Task<IActionResult>> documentsPost)
        where TController : ControllerBase
    {
        const string indexName = "CompatibilityIndex";
        const string otherProviderIndexName = "OtherProviderIndex";

        using var context = new LuceneContext();
        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var store = scope.ServiceProvider.GetRequiredService<IIndexProfileStore>();

            await store.CreateAsync(new IndexProfile { Name = indexName, IndexName = indexName, ProviderName = providerName, Type = "Test" });
            await store.CreateAsync(new IndexProfile { Name = otherProviderIndexName, IndexName = otherProviderIndexName, ProviderName = "Other", Type = "Test" });

            var key = Guid.NewGuid().ToString("n");

            SiteStartup.PermissionsContexts[key] = new PermissionsContext
            {
                UsePermissionsContext = true,
                AuthorizedPermissions =
                [
                    queryApiPermission,
                    .. canQueryIndex ? [IndexingPermissions.QuerySearchIndex] : Array.Empty<Permission>(),
                    .. canViewContent ? [CommonPermissions.ViewContent] : Array.Empty<Permission>(),
                ],
            };

            var httpContext = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext;
            httpContext.Request.Headers["PermissionsContext"] = key;

            var queryManager = new Mock<IQueryManager>();
            queryManager
                .Setup(manager => manager.NewAsync(It.IsAny<string>(), It.IsAny<JsonNode>()))
                .ReturnsAsync(() => new Query());
            queryManager
                .Setup(manager => manager.ExecuteQueryAsync(It.IsAny<Query>(), It.IsAny<IDictionary<string, object>>()))
                .ReturnsAsync(() => new LuceneQueryResults { Items = [new ContentItem { ContentType = "Article", Published = true }] });

            TController[] controllers =
            [
                createWithCompatibilityConstructor(scope.ServiceProvider.GetRequiredService<IAuthorizationService>(), queryManager.Object),
                ActivatorUtilities.CreateInstance<TController>(scope.ServiceProvider, queryManager.Object),
            ];

            foreach (var controller in controllers)
            {
                controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

                foreach (var (action, filtersContentItems) in new[] { (content, true), (contentPost, true), (documents, false), (documentsPost, false) })
                {
                    queryManager.Invocations.Clear();

                    Assert.IsType<NotFoundResult>(await action(controller, "UnknownIndex"));
                    Assert.IsType<NotFoundResult>(await action(controller, otherProviderIndexName));

                    if (!canQueryIndex)
                    {
                        Assert.IsType<ChallengeResult>(await action(controller, indexName));
                        Assert.Empty(queryManager.Invocations);

                        continue;
                    }

                    Assert.Empty(queryManager.Invocations);

                    var result = Assert.IsType<ObjectResult>(await action(controller, indexName));
                    var items = Assert.IsAssignableFrom<IQueryResults>(result.Value).Items;

                    Assert.Equal(filtersContentItems && !canViewContent ? 0 : 1, items.Count());
                }
            }
        });
    }

    private static async Task AssertLuceneIndexNameIsValidatedAsync(LuceneIndexProfileHandler handler)
    {
        var context = new ValidatingContext<IndexProfile>(new IndexProfile
        {
            ProviderName = LuceneConstants.ProviderName,
            IndexName = ".",
            IndexFullName = ".",
        });

        await handler.ValidatingAsync(context);

        Assert.False(context.Result.Succeeded);
    }

    private static async Task AssertSitemapNameIsValidatedAsync(SitemapsStep step, Mock<ISitemapManager> sitemapManager)
    {
        var context = new RecipeExecutionContext
        {
            Name = "Sitemaps",
            Step = new JsonObject
            {
                ["name"] = "Sitemaps",
                ["data"] = new JsonArray(CreateSitemap("Invalid/Name"), CreateSitemap("Valid name")),
            },
        };

        await step.ExecuteAsync(context);

        Assert.Single(context.Errors);
        sitemapManager.Verify(manager => manager.UpdateSitemapAsync(It.IsAny<SitemapType>()), Times.Once);
        sitemapManager.Verify(manager => manager.UpdateSitemapAsync(It.Is<SitemapType>(sitemap => sitemap.Name == "Valid name")), Times.Once);

        static JsonObject CreateSitemap(string name)
        {
            return new JsonObject
            {
                ["$type"] = new JsonDerivedTypeInfo<Sitemap, SitemapType>().DerivedType.TypeDiscriminator.ToString(),
                ["Name"] = name,
            };
        }
    }

    private static IServiceCollection CreateServiceCollection()
    {
        return new ServiceCollection()
            .AddSingleton<IStringLocalizerFactory, NullStringLocalizerFactory>()
            .AddTransient(typeof(IStringLocalizer<>), typeof(StringLocalizer<>))
            .AddOptions()
            .AddTransient<IConfigureOptions<DocumentJsonSerializerOptions>, DocumentJsonSerializerOptionsConfiguration>()
            .AddJsonDerivedTypeInfo<Sitemap, SitemapType>();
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
