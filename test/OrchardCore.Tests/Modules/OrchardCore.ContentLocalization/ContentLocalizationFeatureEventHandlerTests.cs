using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Environment.Shell;
using OrchardCore.Tests.Apis.Context;

namespace OrchardCore.Tests.Modules.OrchardCore.ContentLocalization;

public class ContentLocalizationFeatureEventHandlerTests
{
    [Fact]
    public async Task EnableFeature_ContentLocalization_NotifiesWithLinkToContentTypes()
    {
        using var context = new SiteContext();
        await context.InitializeAsync();

        // The first request builds the pipeline of the tenant, and the link to the content types needs its routes.
        using var response = await context.Client.GetAsync("Login", TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
            var features = (await featuresManager.GetAvailableFeaturesAsync())
                .Where(feature => feature.Id == "OrchardCore.ContentLocalization");

            await featuresManager.EnableFeaturesAsync(features, force: true);

            var notification = Assert.Single(scope.ServiceProvider.GetRequiredService<INotifier>().List());

            using var writer = new StringWriter();
            notification.Message.WriteTo(writer, HtmlEncoder.Default);

            Assert.Equal(NotifyType.Information, notification.Type);
            Assert.Contains($"href=\"/{context.TenantName}/Admin/ContentTypes/List\"", writer.ToString());
        });
    }
}
