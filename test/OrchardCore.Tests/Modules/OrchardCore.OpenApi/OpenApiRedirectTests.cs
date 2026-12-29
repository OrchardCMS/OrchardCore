using OrchardCore.Admin;
using OrchardCore.Environment.Shell;
using OrchardCore.Tests.Apis.Context;

namespace OrchardCore.Tests.Modules.OrchardCore.OpenApi;

public class OpenApiRedirectTests
{
    [Theory]
    [InlineData("Admin")]
    [InlineData("backoffice")]
    public async Task GetDocumentation_AnonymousUser_RedirectsToConfiguredAdmin(string adminUrlPrefix)
    {
        using var context = new SiteContext();
        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
            var feature = (await featuresManager.GetAvailableFeaturesAsync()).Single(feature => feature.Id == "OrchardCore.OpenApi");

            await featuresManager.EnableFeaturesAsync([feature], force: true);
        });

        await context.UsingTenantScopeAsync(scope =>
        {
            scope.ServiceProvider.GetRequiredService<IOptions<AdminOptions>>().Value.AdminUrlPrefix = adminUrlPrefix;

            return Task.CompletedTask;
        });

        var response = await context.Client.GetAsync("swagger", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Equal($"/{context.TenantName}/{adminUrlPrefix}", response.Headers.Location.OriginalString);
    }
}
