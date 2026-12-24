using OrchardCore.Environment.Shell;
using OrchardCore.Tests.Apis.Context;

namespace OrchardCore.Tests.Modules.OrchardCore.Admin;

public class AdminFeatureTests
{
    // The admin renders its menu, breadcrumbs and pagers with the shapes of the Navigation feature,
    // and this recipe enables the Admin feature without listing the Navigation one.
    [Fact]
    public async Task Setup_RecipeWithoutNavigation_EnablesNavigationWithAdmin()
    {
        using var context = new SiteContext { RecipeName = "DynamicContentTypeQueryTest" };

        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();

            var enabledFeatureIds = (await featuresManager.GetEnabledFeaturesAsync()).Select(feature => feature.Id);

            Assert.Contains("OrchardCore.Admin", enabledFeatureIds);
            Assert.Contains("OrchardCore.Navigation", enabledFeatureIds);
        });
    }
}
