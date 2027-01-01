using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.Deployment;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.Entities;
using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Shell;
using OrchardCore.Layers.Deployment;
using OrchardCore.Layers.Drivers;
using OrchardCore.Layers.Models;
using OrchardCore.Layers.Services;
using OrchardCore.Navigation;
using OrchardCore.Recipes.Models;
using OrchardCore.Recipes.Services;
using OrchardCore.Security.Permissions;
using OrchardCore.Settings;
using OrchardCore.Tests.Apis.Context;
using LayersAdminMenu = OrchardCore.Layers.AdminMenu;
using LayersPermissions = OrchardCore.Layers.Permissions;

namespace OrchardCore.Tests.Modules.OrchardCore.Layers;

/// <summary>
/// The core feature renders and imports the layers without the admin pages, for the modules providing their own.
/// </summary>
public class LayersCoreFeatureTests
{
    [Fact]
    public async Task CoreFeature_WithoutAdminPages_ImportsLayersAndZonesAndRendersWidgets()
    {
        using var context = await CreateContextAsync("OrchardCore.Layers.Core");

        await ImportLayersAsync(context);
        await CreateWidgetsAsync(context);

        await context.UsingTenantScopeAsync(async scope =>
        {
            var settings = await scope.ServiceProvider.GetRequiredService<ISiteService>().GetSettingsAsync<LayerSettings>();

            Assert.Equal(["Content", "Footer"], settings.Zones);
        });

        var html = await context.Client.GetStringAsync("", TestContext.Current.CancellationToken);

        // The template wrapping the widgets belongs to the module of the core feature.
        Assert.Contains("widget-container", html);
        Assert.Contains("Widget of the Always layer", html);
        Assert.DoesNotContain("Widget of the Never layer", html);
    }

    [Fact]
    public async Task CoreFeature_WithoutAdminPages_HasNoPagesNorMenus()
    {
        using var context = await CreateContextAsync("OrchardCore.Layers.Core");

        foreach (var path in new[] { "Admin/Layers", "Admin/Layers/Create", "Admin/Layers/Rules/Create" })
        {
            var response = await context.Client.GetAsync(path, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        await context.UsingTenantScopeAsync(async scope =>
        {
            var services = scope.ServiceProvider;

            var enabled = (await services.GetRequiredService<IShellFeaturesManager>().GetEnabledFeaturesAsync()).Select(feature => feature.Id).ToList();
            Assert.Contains("OrchardCore.Layers.Core", enabled);
            Assert.Contains("OrchardCore.Rules", enabled);
            Assert.DoesNotContain("OrchardCore.Layers", enabled);

            Assert.DoesNotContain(services.GetServices<INavigationProvider>(), provider => provider is LayersAdminMenu);
            Assert.DoesNotContain(services.GetServices<IDisplayDriver<ISite>>(), driver => driver is LayerSiteSettingsDisplayDriver);

            // The deployment step is only registered with the Deployment feature, which this tenant doesn't enable.
            Assert.DoesNotContain("OrchardCore.Deployment", enabled);
            Assert.DoesNotContain(services.GetServices<IDeploymentSource>(), source => source is AllLayersDeploymentSource);
        });
    }

    [Fact]
    public async Task CoreFeature_WithoutAdminPages_ProvidesServicesPermissionAndDeployment()
    {
        using var context = await CreateContextAsync("OrchardCore.Layers.Core", "OrchardCore.Deployment");

        await context.UsingTenantScopeAsync(scope =>
        {
            var services = scope.ServiceProvider;

            Assert.NotNull(services.GetRequiredService<ILayerService>());
            Assert.Single(services.GetServices<IPermissionProvider>().OfType<LayersPermissions>());
            Assert.Single(services.GetServices<IDeploymentSource>().OfType<AllLayersDeploymentSource>());

            return Task.CompletedTask;
        });
    }

    [Fact]
    public async Task LayersFeature_Enabled_KeepsPagesServicesAndPermissionGroup()
    {
        using var context = new SiteContext { RecipeName = "SaaS" };
        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
            var features = await featuresManager.GetAvailableFeaturesAsync();
            await featuresManager.EnableFeaturesAsync(features.Where(feature => feature.Id == "OrchardCore.Layers"), force: true);
        });

        await ImportLayersAsync(context);
        await CreateWidgetsAsync(context);

        var html = await context.Client.GetStringAsync("", TestContext.Current.CancellationToken);
        Assert.Contains("Widget of the Always layer", html);

        foreach (var path in new[] { "Admin/Layers", "Admin/Layers/Create", "Admin/Layers/Edit?name=Always", "Admin/Settings/zones" })
        {
            var response = await context.Client.GetAsync(path, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        // Every request changing a rule needs an antiforgery token, which is only validated on POST requests.
        var order = await context.Client.GetAsync("Admin/Layers/Rules/Order?name=Always&conditionId=always&toConditionId=always&toPosition=0", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, order.StatusCode);

        await context.UsingTenantScopeAsync(async scope =>
        {
            var services = scope.ServiceProvider;

            // Each service is registered once, by the core feature.
            Assert.Single(services.GetServices<ILayerService>());
            Assert.Single(services.GetServices<IPermissionProvider>().OfType<LayersPermissions>());
            Assert.Single(services.GetRequiredService<IOptions<MvcOptions>>().Value.Filters.OfType<ServiceFilterAttribute>(), filter => filter.ServiceType == typeof(LayerFilter));

            // The role editor groups the permissions by the last enabled feature of their provider.
            var enabled = (await services.GetRequiredService<IShellFeaturesManager>().GetEnabledFeaturesAsync()).Select(feature => feature.Id).ToHashSet();
            var features = services.GetRequiredService<ITypeFeatureProvider>().GetFeaturesForDependency(typeof(LayersPermissions));
            Assert.Equal("OrchardCore.Layers", features.Last(feature => enabled.Contains(feature.Id)).Id);
        });
    }

    // The core feature is only enabled by dependency. The tests enable it from the configuration of the tenant,
    // rather than from a module depending on it.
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

    private static Task ImportLayersAsync(SiteContext context)
    {
        return context.UsingTenantScopeAsync(async scope =>
        {
            foreach (var step in new[]
            {
                """{"name":"Settings","LayerSettings":{"Zones":["Content","Footer"]}}""",
                """
                {
                  "name": "Layers",
                  "Layers": [
                    { "Name": "Always", "LayerRule": { "Conditions": [{ "$type": "OrchardCore.Rules.Models.BooleanCondition, OrchardCore.Rules", "Name": "BooleanCondition", "ConditionId": "always", "Value": true }] } },
                    { "Name": "Never", "LayerRule": { "Conditions": [{ "$type": "OrchardCore.Rules.Models.BooleanCondition, OrchardCore.Rules", "Name": "BooleanCondition", "ConditionId": "never", "Value": false }] } }
                  ]
                }
                """,
            })
            {
                var json = JsonNode.Parse(step).AsObject();
                var recipeContext = new RecipeExecutionContext { Name = json["name"].ToString(), Step = json };

                foreach (var handler in scope.ServiceProvider.GetServices<IRecipeStepHandler>())
                {
                    await handler.ExecuteAsync(recipeContext);
                }

                Assert.Empty(recipeContext.Errors);
            }
        });
    }

    private static async Task CreateWidgetsAsync(SiteContext context)
    {
        await context.UsingTenantScopeAsync(async scope =>
        {
            await scope.ServiceProvider.GetRequiredService<IContentDefinitionManager>()
                .AlterTypeDefinitionAsync("LayersCoreTestWidget", type => type.Stereotype("Widget"));
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var contentManager = scope.ServiceProvider.GetRequiredService<IContentManager>();

            foreach (var layer in new[] { "Always", "Never" })
            {
                var widget = await contentManager.NewAsync("LayersCoreTestWidget");
                widget.DisplayText = $"Widget of the {layer} layer";
                widget.Weld(new LayerMetadata { Layer = layer, Zone = "Footer", RenderTitle = true });

                await contentManager.CreateAsync(widget, VersionOptions.Published);
            }
        });
    }
}
