using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Html;
using OrchardCore.Admin;
using OrchardCore.Deployment;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Shell;
using OrchardCore.Navigation;
using OrchardCore.Recipes.Models;
using OrchardCore.Recipes.Services;
using OrchardCore.Security.Permissions;
using OrchardCore.Templates;
using OrchardCore.Templates.Deployment;
using OrchardCore.Templates.Services;
using OrchardCore.Tests.Apis.Context;
using TemplateAdminMenu = OrchardCore.Templates.AdminMenu;
using TemplatePermissions = OrchardCore.Templates.Permissions;

namespace OrchardCore.Tests.Modules.OrchardCore.Templates;

/// <summary>
/// The core features render and import the templates without the admin pages, for the modules providing their own.
/// </summary>
public class TemplatesCoreFeaturesTests
{
    [Fact]
    public async Task CoreFeatures_WithoutAdminPages_ImportAndRenderTemplates()
    {
        using var context = await CreateContextAsync("OrchardCore.AdminTemplates.Core");

        await ImportAsync(context, "Templates", "Site");
        await ImportAsync(context, "AdminTemplates", "Admin");

        Assert.Equal("Site template", await RenderAsync(context, isAdmin: false));
        Assert.Equal("Admin template", await RenderAsync(context, isAdmin: true));
    }

    [Fact]
    public async Task CoreFeatures_WithoutAdminPages_HaveNoPagesNorMenus()
    {
        using var context = await CreateContextAsync("OrchardCore.AdminTemplates.Core", "OrchardCore.Templates.Assisted.Core");

        foreach (var path in new[] { "Admin/Templates", "Admin/Templates/Admin", "Admin/Templates/Create" })
        {
            var response = await context.Client.GetAsync(path, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        await context.UsingTenantScopeAsync(async scope =>
        {
            var services = scope.ServiceProvider;

            var enabled = (await services.GetRequiredService<IShellFeaturesManager>().GetEnabledFeaturesAsync()).Select(feature => feature.Id).ToList();
            Assert.Contains("OrchardCore.Templates.Core", enabled);
            Assert.DoesNotContain("OrchardCore.Templates", enabled);
            Assert.DoesNotContain("OrchardCore.AdminTemplates", enabled);
            Assert.DoesNotContain("OrchardCore.Templates.Assisted", enabled);

            // The deployment steps are only registered with the Deployment feature, which this tenant doesn't enable.
            Assert.DoesNotContain("OrchardCore.Deployment", enabled);
            Assert.DoesNotContain(services.GetServices<IDeploymentSource>(), source => source is AllTemplatesDeploymentSource or AllAdminTemplatesDeploymentSource);

            Assert.DoesNotContain(services.GetServices<INavigationProvider>(), provider => provider is TemplateAdminMenu or AdminTemplatesAdminMenu);
        });
    }

    [Fact]
    public async Task CoreFeatures_WithoutAdminPages_ProvideServicesPermissionsAndDeployment()
    {
        using var context = await CreateContextAsync("OrchardCore.AdminTemplates.Core", "OrchardCore.Templates.Assisted.Core", "OrchardCore.Deployment");

        await context.UsingTenantScopeAsync(async scope =>
        {
            var services = scope.ServiceProvider;

            Assert.NotNull(services.GetRequiredService<TemplatesManager>());
            Assert.NotNull(services.GetRequiredService<AdminTemplatesManager>());
            Assert.NotNull(services.GetRequiredService<TemplateOverridesManager>());

            var source = services.GetRequiredService<SourceTemplatesService>().GetSource(FeatureTemplateSource.SourceName);
            Assert.NotEmpty(await source.GetTemplatesAsync(adminTemplates: false, FeatureTemplateSource.AllFeaturesScope));

            var providers = services.GetServices<IPermissionProvider>().ToList();
            Assert.Single(providers.OfType<TemplatePermissions>());
            Assert.Single(providers.OfType<AdminTemplatesPermissions>());

            var deploymentSources = services.GetServices<IDeploymentSource>().ToList();
            Assert.Single(deploymentSources.OfType<AllTemplatesDeploymentSource>());
            Assert.Single(deploymentSources.OfType<AllAdminTemplatesDeploymentSource>());

            // The views of the deployment steps belong to the module of the core features.
            var shapeTable = await services.GetRequiredService<IShapeTableManager>().GetShapeTableAsync(themeId: null);
            Assert.True(shapeTable.Bindings.ContainsKey("AllTemplatesDeploymentStep_Fields_Edit"));
            Assert.True(shapeTable.Bindings.ContainsKey("AllAdminTemplatesDeploymentStep_Fields_Edit"));
        });
    }

    [Fact]
    public async Task TemplatesFeatures_Enabled_KeepPagesServicesAndPermissionGroup()
    {
        using var context = new SiteContext { RecipeName = "SaaS" };
        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
            var features = await featuresManager.GetAvailableFeaturesAsync();
            await featuresManager.EnableFeaturesAsync(features.Where(feature => feature.Id == "OrchardCore.AdminTemplates"), force: true);
        });

        await ImportAsync(context, "Templates", "Site");
        await ImportAsync(context, "AdminTemplates", "Admin");

        Assert.Equal("Site template", await RenderAsync(context, isAdmin: false));
        Assert.Equal("Admin template", await RenderAsync(context, isAdmin: true));

        foreach (var path in new[] { "Admin/Templates", "Admin/Templates/Admin" })
        {
            var response = await context.Client.GetAsync(path, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        await context.UsingTenantScopeAsync(async scope =>
        {
            var services = scope.ServiceProvider;

            // Each service is registered once, by the core features.
            Assert.Single(services.GetServices<IShapeBindingResolver>().OfType<TemplatesShapeBindingResolver>());
            Assert.Single(services.GetServices<IShapeBindingResolver>().OfType<AdminTemplatesShapeBindingResolver>());
            Assert.Single(services.GetServices<IPermissionProvider>().OfType<TemplatePermissions>());
            Assert.Single(services.GetServices<IPermissionProvider>().OfType<AdminTemplatesPermissions>());

            // The role editor groups the permissions by the last enabled feature of their provider.
            var enabled = (await services.GetRequiredService<IShellFeaturesManager>().GetEnabledFeaturesAsync()).Select(feature => feature.Id).ToHashSet();
            var typeFeatureProvider = services.GetRequiredService<ITypeFeatureProvider>();

            foreach (var type in new[] { typeof(TemplatePermissions), typeof(AdminTemplatesPermissions) })
            {
                Assert.Equal("OrchardCore.Templates", typeFeatureProvider.GetFeaturesForDependency(type).Last(feature => enabled.Contains(feature.Id)).Id);
            }
        });
    }

    // The core features are only enabled by dependency. The tests enable them from the configuration of the tenant,
    // rather than from a module depending on them.
    private static async Task<SiteContext> CreateContextAsync(params string[] features)
    {
        var context = new SiteContext { RecipeName = "SaaS" };
        await context.InitializeAsync();

        var settings = await SiteContext.ShellSettingsManager.LoadSettingsAsync(context.TenantName);

        for (var i = 0; i < features.Length; i++)
        {
            settings[$"Features:{i}"] = features[i];
        }

        await SiteContext.ShellHost.UpdateShellSettingsAsync(settings);

        return context;
    }

    private static Task ImportAsync(SiteContext context, string step, string content)
        => context.UsingTenantScopeAsync(async scope =>
        {
            var recipeContext = new RecipeExecutionContext
            {
                Name = step,
                Step = new JsonObject
                {
                    ["name"] = step,
                    [step] = new JsonObject
                    {
                        ["TemplatesCoreTest"] = new JsonObject { ["Content"] = $"{content} {{{{ 'template' }}}}" },
                    },
                },
            };

            foreach (var handler in scope.ServiceProvider.GetServices<IRecipeStepHandler>())
            {
                await handler.ExecuteAsync(recipeContext);
            }

            Assert.Empty(recipeContext.Errors);
        });

    private static async Task<string> RenderAsync(SiteContext context, bool isAdmin)
    {
        string html = null;

        await context.UsingTenantScopeAsync(async scope =>
        {
            var services = scope.ServiceProvider;

            if (isAdmin)
            {
                AdminAttribute.Apply(services.GetRequiredService<IHttpContextAccessor>().HttpContext);
            }

            var shape = await services.GetRequiredService<IShapeFactory>().CreateAsync("TemplatesCoreTest");
            var content = await services.GetRequiredService<IDisplayHelper>().ShapeExecuteAsync(shape);

            using var writer = new StringWriter();
            content.WriteTo(writer, HtmlEncoder.Default);
            html = writer.ToString();
        });

        return html;
    }
}
