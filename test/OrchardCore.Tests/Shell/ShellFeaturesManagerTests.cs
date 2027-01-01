using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Shell;
using OrchardCore.Tests.Apis.Context;
using OrchardCore.Users;

namespace OrchardCore.Tests.Shell;

public class ShellFeaturesManagerTests
{
    // On a SaaS site, 'OrchardCore.Users' is enabled with its dependency 'OrchardCore.Roles.Core', which is enabled by dependency only.
    private const string RolesCore = "OrchardCore.Roles.Core";
    private const string UsersTimeZone = "OrchardCore.Users.TimeZone";

    [Fact]
    public async Task EnableFeatures_NotForcedAndDependenciesEnabled_EnablesFeature()
    {
        using var context = await CreateSiteAsync();

        Assert.Superset(new HashSet<string> { UserConstants.Features.Users, RolesCore }, await GetEnabledFeatureIdsAsync(context));

        var (_, enabled) = await UpdateFeaturesAsync(context, enable: [UsersTimeZone]);

        // The features enabled by dependency only are always disabled first, so the ones still needed are enabled again.
        Assert.Contains(UsersTimeZone, enabled);
        Assert.Contains(RolesCore, enabled);
        Assert.DoesNotContain(UserConstants.Features.Users, enabled);

        Assert.Superset(
            new HashSet<string> { UserConstants.Features.Users, RolesCore, UsersTimeZone },
            await GetEnabledFeatureIdsAsync(context));
    }

    [Theory]
    [InlineData(UserConstants.Features.UserRegistration, "OrchardCore.Email")]
    [InlineData(UserConstants.Features.AuthenticatorApp, UserConstants.Features.TwoFactorAuthentication)] // Enabled by dependency only.
    public async Task EnableFeatures_NotForcedAndDependencyDisabled_EnablesNothing(string featureId, string missingDependencyId)
    {
        using var context = await CreateSiteAsync();

        var initialIds = await GetEnabledFeatureIdsAsync(context);
        Assert.DoesNotContain(missingDependencyId, initialIds);

        var (_, enabled) = await UpdateFeaturesAsync(context, enable: [featureId]);

        Assert.Empty(enabled);
        Assert.Equal(initialIds, await GetEnabledFeatureIdsAsync(context));
    }

    [Theory]
    [InlineData(UserConstants.Features.UserRegistration, "OrchardCore.Email")]
    [InlineData(UserConstants.Features.AuthenticatorApp, UserConstants.Features.TwoFactorAuthentication)]
    public async Task EnableFeatures_ForcedAndDependencyDisabled_EnablesFeatureAndDependency(string featureId, string missingDependencyId)
    {
        using var context = await CreateSiteAsync();

        var (_, enabled) = await UpdateFeaturesAsync(context, enable: [featureId], force: true);

        Assert.Superset(new HashSet<string> { featureId, missingDependencyId }, enabled);
        Assert.Superset(new HashSet<string> { featureId, missingDependencyId }, await GetEnabledFeatureIdsAsync(context));
    }

    [Fact]
    public async Task UpdateFeatures_NotForcedAndDependencyDisabledBySameUpdate_DoesNotEnableFeature()
    {
        using var context = await CreateSiteAsync();

        await UpdateFeaturesAsync(context, enable: ["OrchardCore.Email"], force: true);

        var (disabled, enabled) = await UpdateFeaturesAsync(
            context,
            disable: ["OrchardCore.Email"],
            enable: [UserConstants.Features.UserRegistration]);

        Assert.Contains("OrchardCore.Email", disabled);
        Assert.Empty(enabled);

        var enabledIds = await GetEnabledFeatureIdsAsync(context);
        Assert.DoesNotContain("OrchardCore.Email", enabledIds);
        Assert.DoesNotContain(UserConstants.Features.UserRegistration, enabledIds);
    }

    [Fact]
    public async Task DisableFeatures_NotForcedAndNoDependentEnabled_DisablesFeatureAndUnusedDependencies()
    {
        using var context = await CreateSiteAsync();

        var initialIds = await GetEnabledFeatureIdsAsync(context);

        await UpdateFeaturesAsync(context, enable: [UserConstants.Features.AuthenticatorApp], force: true);

        Assert.Contains(UserConstants.Features.TwoFactorAuthentication, await GetEnabledFeatureIdsAsync(context));

        var (disabled, _) = await UpdateFeaturesAsync(context, disable: [UserConstants.Features.AuthenticatorApp]);

        Assert.Contains(UserConstants.Features.AuthenticatorApp, disabled);

        // The dependencies enabled by dependency only are disabled with it, except the ones that other features need.
        Assert.Equal(initialIds, await GetEnabledFeatureIdsAsync(context));
        Assert.Contains(RolesCore, initialIds);
    }

    [Fact]
    public async Task DisableFeatures_NotForcedAndDependentEnabled_DoesNotDisableFeature()
    {
        using var context = await CreateSiteAsync();

        await UpdateFeaturesAsync(context, enable: [UsersTimeZone], force: true);

        var (disabled, _) = await UpdateFeaturesAsync(context, disable: [UserConstants.Features.Users]);

        Assert.DoesNotContain(UserConstants.Features.Users, disabled);
        Assert.Superset(
            new HashSet<string> { UserConstants.Features.Users, UsersTimeZone },
            await GetEnabledFeatureIdsAsync(context));
    }

    private static async Task<SiteContext> CreateSiteAsync()
    {
        var context = new SiteContext()
            .WithRecipe("Minimal");

        await context.InitializeAsync();

        return context;
    }

    private static async Task<(HashSet<string> Disabled, HashSet<string> Enabled)> UpdateFeaturesAsync(
        SiteContext context,
        string[] disable = null,
        string[] enable = null,
        bool force = false)
    {
        IEnumerable<IFeatureInfo> disabled = [];
        IEnumerable<IFeatureInfo> enabled = [];

        await context.UsingTenantScopeAsync(async scope =>
        {
            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
            var features = await featuresManager.GetAvailableFeaturesAsync();

            (disabled, enabled) = await featuresManager.UpdateFeaturesAsync(
                features.Where(feature => disable?.Contains(feature.Id) == true).ToArray(),
                features.Where(feature => enable?.Contains(feature.Id) == true).ToArray(),
                force);
        });

        await context.WaitForDeferredTasksAsync(TestContext.Current.CancellationToken);

        return (disabled.Select(feature => feature.Id).ToHashSet(), enabled.Select(feature => feature.Id).ToHashSet());
    }

    private static async Task<HashSet<string>> GetEnabledFeatureIdsAsync(SiteContext context)
    {
        HashSet<string> featureIds = null;

        await context.UsingTenantScopeAsync(async scope =>
        {
            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();

            featureIds = (await featuresManager.GetEnabledFeaturesAsync()).Select(feature => feature.Id).ToHashSet();
        });

        return featureIds;
    }
}
