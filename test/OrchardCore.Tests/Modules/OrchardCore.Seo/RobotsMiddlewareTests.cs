using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;
using OrchardCore.Modules.FileProviders;
using OrchardCore.Seo;
using OrchardCore.Seo.Services;

namespace OrchardCore.Tests.Modules.OrchardCore.Seo;

public class RobotsMiddlewareTests
{
    [Fact]
    public async Task Get_StaticRobotsFile_ServesStaticFile()
    {
        // Arrange: a root static file provider holding robots.txt, then a media-like provider registered last, as the
        // media feature is, which also holds a robots.txt file under its virtual path base.
        var staticContent = "User-agent: *\nDisallow: /from-static-file\n";

        using var host = await CreateHostAsync(
            [
                new TestStaticFileProvider(staticContent),
                new TestVirtualPathBaseStaticFileProvider("User-agent: *\nDisallow: /from-media\n", "/media"),
            ],
            TestContext.Current.CancellationToken);

        // Act
        var response = await host.GetTestClient().GetAsync("/robots.txt", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/plain", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(staticContent, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Get_NoStaticRobotsFile_ServesGeneratedContent()
    {
        // Arrange
        using var host = await CreateHostAsync(
            [
                new TestStaticFileProvider(null),
                new TestVirtualPathBaseStaticFileProvider("User-agent: *\nDisallow: /from-media\n", "/media"),
            ],
            TestContext.Current.CancellationToken);

        // Act
        var response = await host.GetTestClient().GetAsync("/robots.txt", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            "User-agent: *\nDisallow: /generated\n",
            (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Replace("\r\n", "\n"));
    }

    private static async Task<IHost> CreateHostAsync(IEnumerable<IStaticFileProvider> staticFileProviders, CancellationToken cancellationToken)
    {
        var seoStartup = new global::OrchardCore.Seo.Startup();

        var builder = Host.CreateDefaultBuilder()
            .ConfigureWebHostDefaults(webBuilder =>
            {
                webBuilder.UseTestServer();
                webBuilder.ConfigureServices(services =>
                {
                    services.AddRouting();
                    services.AddScoped<IRobotsFileService, RobotsFileService>();
                    services.AddSingleton<IRobotsHandler>(new TestRobotsHandler(builder => builder.ForAllUserAgents().Disallow("/generated")));

                    foreach (var staticFileProvider in staticFileProviders)
                    {
                        services.AddSingleton(staticFileProvider);
                    }
                });

                webBuilder.Configure(app =>
                {
                    app.UseRouting();

                    var routes = (IEndpointRouteBuilder)app.Properties["__EndpointRouteBuilder"];
                    seoStartup.Configure(app, routes, app.ApplicationServices);

                    app.UseEndpoints(_ => { });
                });
            });

        return await builder.StartAsync(cancellationToken);
    }
}
