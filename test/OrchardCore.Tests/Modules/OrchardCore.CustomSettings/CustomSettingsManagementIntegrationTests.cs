using System.Security.Claims;
using System.Text.Json.Nodes;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.CustomSettings;
using OrchardCore.CustomSettings.Services;
using OrchardCore.Environment.Shell;
using OrchardCore.Security.Permissions;
using OrchardCore.Settings;
using OrchardCore.Tests.Apis.Context;
using YesSql;

namespace OrchardCore.Tests.Modules.OrchardCore.CustomSettings;

public class CustomSettingsManagementIntegrationTests
{
    [Fact]
    public async Task UpdateAsync_PersistsOnlyEmbeddedSiteSettingsResource()
    {
        using var context = new SiteContext();

        await context.InitializeAsync();
        await EnableFeatureAsync(context, "OrchardCore.CustomSettings");
        await context.WaitForDeferredTasksAsync(TestContext.Current.CancellationToken);

        const string typeName = "RemoteManagedSettings";
        const string partName = "RemoteManagedSettingsPart";

        await context.UsingTenantScopeAsync(async scope =>
        {
            var contentDefinitionManager = scope.ServiceProvider.GetRequiredService<IContentDefinitionManager>();
            await contentDefinitionManager.AlterPartDefinitionAsync(partName, part => { });
            await contentDefinitionManager.AlterTypeDefinitionAsync(typeName, type => type
                .Stereotype(CustomSettingsConstants.Stereotype)
                .WithPart(partName));

            var permission = global::OrchardCore.CustomSettings.Permissions.CreatePermissionName(typeName);
            var user = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(global::OrchardCore.Security.Permissions.Permission.ClaimType, permission)],
                "Test"));
            var service = scope.ServiceProvider.GetRequiredService<CustomSettingsManagementService>();

            var result = await service.UpdateAsync(
                user,
                typeName,
                new JsonObject
                {
                    [partName] = new JsonObject
                    {
                        ["Value"] = "persisted",
                    },
                });

            Assert.Equal(CustomSettingsManagementStatus.Success, result.Status);
            Assert.Equal("persisted", result.Value[partName]?["Value"]?.GetValue<string>());
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var site = await scope.ServiceProvider.GetRequiredService<ISiteService>().GetSiteSettingsAsync();
            Assert.Equal(
                "persisted",
                site.Properties[typeName]?[partName]?["Value"]?.GetValue<string>());

            var contentItems = await scope.ServiceProvider
                .GetRequiredService<YesSql.ISession>()
                .Query<ContentItem>()
                .ListAsync();
            Assert.DoesNotContain(contentItems, item => item.ContentType == typeName);
        });
    }

    [Fact]
    public async Task Update_WidgetWithALiquidTemplate_RequiresTheLiquidPermission()
    {
        var permissions = new PermissionsContext();
        using var context = new SiteContext().WithPermissionsContext(permissions);
        await context.InitializeAsync();
        await EnableFeatureAsync(context, "OrchardCore.CustomSettings");
        await context.WaitForDeferredTasksAsync(TestContext.Current.CancellationToken);

        await context.UsingTenantScopeAsync(async scope =>
        {
            var contentDefinitionManager = scope.ServiceProvider.GetRequiredService<IContentDefinitionManager>();
            await contentDefinitionManager.AlterPartDefinitionAsync("BannerPart", part => { });
            await contentDefinitionManager.AlterTypeDefinitionAsync("Banner", type => type
                .Stereotype(CustomSettingsConstants.Stereotype)
                .WithPart("BannerPart"));
            await contentDefinitionManager.AlterTypeDefinitionAsync("TemplateWidget", type => type
                .Stereotype("Widget")
                .WithPart("LiquidPart"));
        });

        permissions.UsePermissionsContext = true;
        permissions.AuthorizedPermissions = [new Permission("ManageCustomSettings_Banner")];

        var text = new JsonObject { ["BannerPart"] = new JsonObject { ["Text"] = "Hello" } };
        var widget = new JsonObject
        {
            ["BannerPart"] = new JsonObject
            {
                ["Widgets"] = new JsonArray(new JsonObject
                {
                    ["ContentType"] = "TemplateWidget",
                    ["LiquidPart"] = new JsonObject { ["Liquid"] = "{{ Site.SiteName }}" },
                }),
            },
        };

        Assert.Equal(CustomSettingsManagementStatus.Success, await UpdateAsync(text));
        Assert.Equal(CustomSettingsManagementStatus.Forbidden, await UpdateAsync(widget));

        permissions.AuthorizedPermissions = [.. permissions.AuthorizedPermissions, global::OrchardCore.Liquid.Permissions.ManageLiquidTemplates];

        Assert.Equal(CustomSettingsManagementStatus.Success, await UpdateAsync(widget));

        async Task<CustomSettingsManagementStatus> UpdateAsync(JsonObject input)
        {
            CustomSettingsManagementStatus status = default;
            await context.UsingTenantScopeAsync(async scope =>
            {
                // The authorization handler of the test site reads the permissions that the request refers to.
                SiteContext.HttpContextAccessor.HttpContext.Request.Headers["PermissionsContext"] =
                    context.Client.DefaultRequestHeaders.GetValues("PermissionsContext").Single();
                var service = scope.ServiceProvider.GetRequiredService<CustomSettingsManagementService>();
                var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "Editor")], "Test"));
                status = (await service.UpdateAsync(user, "Banner", input)).Status;
            });

            return status;
        }
    }

    private static async Task EnableFeatureAsync(SiteContext context, string featureId)
    {
        await context.UsingTenantScopeAsync(async scope =>
        {
            var shellFeaturesManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
            var feature = (await shellFeaturesManager.GetAvailableFeaturesAsync())
                .Single(feature => feature.Id == featureId);

            await shellFeaturesManager.EnableFeaturesAsync([feature], force: true);
        });
    }
}
