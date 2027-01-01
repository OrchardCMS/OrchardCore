using System.Text.Json.Nodes;
using OrchardCore.Entities;
using OrchardCore.Environment.Shell;
using OrchardCore.Settings;
using OrchardCore.Tests.Apis.Context;
using OrchardCore.Users;
using OrchardCore.Users.Models;

namespace OrchardCore.Tests.Modules.OrchardCore.Users;

public class PhoneFeatureMigrationTests
{
    [Fact]
    public async Task UpdateFrom15_ExistingSite_MovesSettingAndEnablesPhoneFeature()
    {
        using var context = new SiteContext()
            .WithRecipe("SaaS");

        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
            Assert.False(await featuresManager.IsFeatureEnabledAsync(UserConstants.Features.Phone));

            var siteService = scope.ServiceProvider.GetRequiredService<ISiteService>();
            var site = await siteService.LoadSiteSettingsAsync();
            site.Properties[nameof(LoginSettings)] = new JsonObject
            {
                [nameof(LoginSettings.AllowChangingEmail)] = true,
                [nameof(PhoneLoginSettings.AllowChangingPhoneNumber)] = false,
            };

            await siteService.UpdateSiteSettingsAsync(site);
        });

        await context.UsingTenantScopeAsync(scope =>
        {
            global::OrchardCore.Users.Migrations.UpdateFrom15();

            return Task.CompletedTask;
        });

        await context.WaitForDeferredTasksAsync(CancellationToken.None);

        await context.UsingTenantScopeAsync(async scope =>
        {
            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
            Assert.True(await featuresManager.IsFeatureEnabledAsync(UserConstants.Features.Phone));

            var siteService = scope.ServiceProvider.GetRequiredService<ISiteService>();
            var site = await siteService.GetSiteSettingsAsync();
            Assert.False(site.GetOrCreate<PhoneLoginSettings>().AllowChangingPhoneNumber);
            Assert.True(site.GetOrCreate<LoginSettings>().AllowChangingEmail);
            Assert.False(site.Properties[nameof(LoginSettings)].AsObject().ContainsKey(nameof(PhoneLoginSettings.AllowChangingPhoneNumber)));
        });
    }
}
