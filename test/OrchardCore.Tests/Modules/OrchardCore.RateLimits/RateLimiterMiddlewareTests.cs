using System.Security.Claims;
using GraphQL;
using GraphQL.Execution;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using OrchardCore.Apis.GraphQL;
using OrchardCore.Entities;
using OrchardCore.Modules;
using OrchardCore.Modules.FileProviders;
using OrchardCore.RateLimits;
using OrchardCore.RateLimits.Core;
using OrchardCore.RateLimits.Models;
using OrchardCore.RateLimits.Services;
using OrchardCore.Seo;
using OrchardCore.Seo.Services;

namespace OrchardCore.Tests.Modules.OrchardCore.RateLimits;

public class RateLimiterMiddlewareTests
{
    private const string TestUserHeaderName = "X-Test-User";

    [Fact]
    public async Task Not_CountStaticAssetsAgainstGlobalRateLimit_Succeeds()
    {
        using var staticAssetDirectory = new StaticAssetDirectory();
        using var host = await CreateHostAsync(
            staticAssetDirectory.Path,
            configureRouteLimits: null,
            enabledPolicies:
            [
                CreateGlobalFixedWindowPolicy("Global", 1, 60),
            ],
            cancellationToken: TestContext.Current.CancellationToken);

        var client = host.GetTestClient();

        for (var i = 0; i < 3; i++)
        {
            var assetResponse = await client.GetAsync("/asset.txt", TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.OK, assetResponse.StatusCode);
            Assert.Equal("static-asset", await assetResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        }

        var firstTenantResponse = await client.GetAsync("/tenant/limited", TestContext.Current.CancellationToken);
        var secondTenantResponse = await client.GetAsync("/tenant/limited", TestContext.Current.CancellationToken);
        var assetAfterLimitResponse = await client.GetAsync("/asset.txt", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, firstTenantResponse.StatusCode);
        Assert.Equal("tenant-response", await firstTenantResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(HttpStatusCode.TooManyRequests, secondTenantResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, assetAfterLimitResponse.StatusCode);
    }

    [Fact]
    public async Task Apply_GlobalPolicyPerSignedInUserOtherwisePerIpAddress_Succeeds()
    {
        using var staticAssetDirectory = new StaticAssetDirectory();
        using var host = await CreateHostAsync(
            staticAssetDirectory.Path,
            configureRouteLimits: null,
            enabledPolicies:
            [
                CreateGlobalFixedWindowPolicy("Global", 1, 60),
            ],
            cancellationToken: TestContext.Current.CancellationToken);

        var client = host.GetTestClient();

        // All the requests share the same IP address, like the users of an office behind a single gateway.
        var firstUserResponse = await GetAsUserAsync(client, "/tenant/limited", "first-user");
        var firstUserRejectedResponse = await GetAsUserAsync(client, "/tenant/limited", "first-user");
        var secondUserResponse = await GetAsUserAsync(client, "/tenant/limited", "second-user");
        var anonymousResponse = await client.GetAsync("/tenant/limited", TestContext.Current.CancellationToken);
        var anonymousRejectedResponse = await client.GetAsync("/tenant/limited", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, firstUserResponse.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, firstUserRejectedResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, secondUserResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, anonymousResponse.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, anonymousRejectedResponse.StatusCode);
    }

    [Fact]
    public async Task Not_CountExcludedPathsAgainstGlobalPolicies_Succeeds()
    {
        using var staticAssetDirectory = new StaticAssetDirectory();
        using var host = await CreateHostAsync(
            staticAssetDirectory.Path,
            configureRouteLimits: options => options.ExcludePathFromGlobalPolicies("/tenant/other"),
            enabledPolicies:
            [
                CreateGlobalFixedWindowPolicy("Global", 1, 60),
            ],
            cancellationToken: TestContext.Current.CancellationToken);

        var client = host.GetTestClient();

        for (var i = 0; i < 3; i++)
        {
            var excludedResponse = await client.GetAsync("/tenant/other", TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.OK, excludedResponse.StatusCode);
        }

        var firstLimitedResponse = await client.GetAsync("/tenant/limited", TestContext.Current.CancellationToken);
        var secondLimitedResponse = await client.GetAsync("/tenant/limited", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, firstLimitedResponse.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, secondLimitedResponse.StatusCode);
    }

    [Fact]
    public async Task Apply_EndpointPoliciesToPathsExcludedFromGlobalPolicies_Succeeds()
    {
        using var staticAssetDirectory = new StaticAssetDirectory();
        using var host = await CreateHostAsync(
            staticAssetDirectory.Path,
            configureRouteLimits: options => options.ExcludePathFromGlobalPolicies("/tenant/other"),
            enabledPolicies:
            [
                CreateEndpointFixedWindowPolicy("OtherPolicy", "/tenant/other", 1, 60),
            ],
            cancellationToken: TestContext.Current.CancellationToken);

        var client = host.GetTestClient();

        var firstResponse = await client.GetAsync("/tenant/other", TestContext.Current.CancellationToken);
        var secondResponse = await client.GetAsync("/tenant/other", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, secondResponse.StatusCode);
    }

    [Fact]
    public async Task Reject_GlobalFixedWindowPolicy_AddsRetryAfter()
    {
        using var staticAssetDirectory = new StaticAssetDirectory();
        using var host = await CreateHostAsync(
            staticAssetDirectory.Path,
            configureRouteLimits: null,
            enabledPolicies: [CreateGlobalFixedWindowPolicy("Global", 1, 60)],
            cancellationToken: TestContext.Current.CancellationToken);
        var client = host.GetTestClient();

        await client.GetAsync("/tenant/limited", TestContext.Current.CancellationToken);
        var rejected = await client.GetAsync("/tenant/limited", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.InRange(rejected.Headers.RetryAfter.Delta.Value.TotalSeconds, 1, 60);
    }

    [Fact]
    public async Task Reject_SlidingWindowPolicyChainedWithAGlobalOne_AddsRetryAfter()
    {
        using var staticAssetDirectory = new StaticAssetDirectory();
        using var host = await CreateHostAsync(
            staticAssetDirectory.Path,
            configureRouteLimits: null,
            enabledPolicies:
            [
                CreateGlobalFixedWindowPolicy("Global", 100, 60),
                CreateEndpointSlidingWindowPolicy("Sliding", "/tenant/other", 1, 60, 2),
            ],
            cancellationToken: TestContext.Current.CancellationToken);
        var client = host.GetTestClient();

        await client.GetAsync("/tenant/other", TestContext.Current.CancellationToken);
        var rejected = await client.GetAsync("/tenant/other", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.InRange(rejected.Headers.RetryAfter.Delta.Value.TotalSeconds, 1, 60);
    }

    [Fact]
    public async Task Reject_ApiRequest_WritesProblemDetailsWithTheCode()
    {
        using var staticAssetDirectory = new StaticAssetDirectory();
        using var host = await CreateHostAsync(
            staticAssetDirectory.Path,
            configureRouteLimits: null,
            enabledPolicies: [CreateGlobalFixedWindowPolicy("Global", 1, 60)],
            cancellationToken: TestContext.Current.CancellationToken);
        var client = host.GetTestClient();

        await client.GetAsync("/api/limited", TestContext.Current.CancellationToken);
        var rejected = await client.GetAsync("/api/limited", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.Equal("application/problem+json", rejected.Content.Headers.ContentType?.MediaType);
        Assert.Contains("\"code\":\"rate_limited\"", await rejected.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Reject_OtherRequest_WritesNoBody()
    {
        using var staticAssetDirectory = new StaticAssetDirectory();
        using var host = await CreateHostAsync(
            staticAssetDirectory.Path,
            configureRouteLimits: null,
            enabledPolicies: [CreateGlobalFixedWindowPolicy("Global", 1, 60)],
            cancellationToken: TestContext.Current.CancellationToken);
        var client = host.GetTestClient();

        await client.GetAsync("/tenant/limited", TestContext.Current.CancellationToken);
        var rejected = await client.GetAsync("/tenant/limited", TestContext.Current.CancellationToken);

        Assert.Empty(await rejected.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Apply_ShortRouteLimitToNamedTenantRoute_Succeeds()
    {
        using var staticAssetDirectory = new StaticAssetDirectory();
        using var host = await CreateHostAsync(
            staticAssetDirectory.Path,
            configureRouteLimits: options =>
            {
                options.AddRouteRateLimit(
                    "TenantLimitedRoute",
                    HttpMethods.Get,
                    RateLimitPartitionHelpers.CreateFixedWindowPerIpPolicy(
                        "tenant-limited",
                        1,
                        TimeSpan.FromSeconds(5)));
            },
            enabledPolicies:
            [
                CreateGlobalFixedWindowPolicy("Global", 10, 60),
            ],
            cancellationToken: TestContext.Current.CancellationToken);

        var client = host.GetTestClient();

        var firstTenantResponse = await client.GetAsync("/tenant/limited", TestContext.Current.CancellationToken);
        var secondTenantResponse = await client.GetAsync("/tenant/limited", TestContext.Current.CancellationToken);
        var otherTenantResponse = await client.GetAsync("/tenant/other", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, firstTenantResponse.StatusCode);
        Assert.Equal("tenant-response", await firstTenantResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(HttpStatusCode.TooManyRequests, secondTenantResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, otherTenantResponse.StatusCode);
        Assert.Equal("other-tenant-response", await otherTenantResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RouteRejectionHandler_AnyLimiterRejectsRoute_WritesResponse()
    {
        using var staticAssetDirectory = new StaticAssetDirectory();
        using var host = await CreateHostAsync(
            staticAssetDirectory.Path,
            configureRouteLimits: options =>
            {
                options.AddRouteRejectionHandler("TenantLimitedRoute", static async (context, cancellationToken) =>
                {
                    context.HttpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
                    await context.HttpContext.Response.WriteAsync("slow_down", cancellationToken);
                });
            },
            enabledPolicies:
            [
                CreateGlobalFixedWindowPolicy("Global", 1, 60),
            ],
            cancellationToken: TestContext.Current.CancellationToken);

        var client = host.GetTestClient();

        var firstTenantResponse = await client.GetAsync("/tenant/limited", TestContext.Current.CancellationToken);
        var secondTenantResponse = await client.GetAsync("/tenant/limited", TestContext.Current.CancellationToken);
        var otherTenantResponse = await client.GetAsync("/tenant/other", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, firstTenantResponse.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, secondTenantResponse.StatusCode);
        Assert.Equal("slow_down", await secondTenantResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(HttpStatusCode.TooManyRequests, otherTenantResponse.StatusCode);
        Assert.Empty(await otherTenantResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Apply_EndpointSpecificPoliciesWithoutGlobalPolicies_Succeeds()
    {
        using var staticAssetDirectory = new StaticAssetDirectory();
        using var host = await CreateHostAsync(
            staticAssetDirectory.Path,
            configureRouteLimits: null,
            enabledPolicies:
            [
                CreateEndpointFixedWindowPolicy("TenantLimitedPolicy", "/tenant/limited", 1, 60),
            ],
            cancellationToken: TestContext.Current.CancellationToken);

        var client = host.GetTestClient();

        var firstLimitedResponse = await client.GetAsync("/tenant/limited", TestContext.Current.CancellationToken);
        var secondLimitedResponse = await client.GetAsync("/tenant/limited", TestContext.Current.CancellationToken);
        var firstOtherResponse = await client.GetAsync("/tenant/other", TestContext.Current.CancellationToken);
        var secondOtherResponse = await client.GetAsync("/tenant/other", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, firstLimitedResponse.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, secondLimitedResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, firstOtherResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, secondOtherResponse.StatusCode);
        Assert.Equal("other-tenant-response", await secondOtherResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Apply_GroupSpecificPoliciesToGroupedEndpoints_Succeeds()
    {
        using var staticAssetDirectory = new StaticAssetDirectory();
        using var host = await CreateHostAsync(
            staticAssetDirectory.Path,
            configureRouteLimits: options =>
            {
                options.AddGroupRateLimit(
                    "tenant-authentication",
                    RateLimitPartitionHelpers.CreateFixedWindowPerIpPolicy(
                        "tenant-authentication",
                        1,
                        TimeSpan.FromSeconds(5)));
            },
            enabledPolicies: [],
            cancellationToken: TestContext.Current.CancellationToken);

        var client = host.GetTestClient();

        var firstGroupedResponse = await client.GetAsync("/tenant/grouped", TestContext.Current.CancellationToken);
        var secondGroupedResponse = await client.GetAsync("/tenant/grouped", TestContext.Current.CancellationToken);
        var otherTenantResponse = await client.GetAsync("/tenant/other", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, firstGroupedResponse.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, secondGroupedResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, otherTenantResponse.StatusCode);
        Assert.Equal("other-tenant-response", await otherTenantResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Apply_EndpointSpecificPoliciesToRobotsTxt_Succeeds()
    {
        using var host = await CreateSeoHostAsync(
            [
                CreateEndpointFixedWindowPolicy("Robots", "/robots.txt", 1, 60),
            ],
            TestContext.Current.CancellationToken);

        var client = host.GetTestClient();

        var firstRobotsResponse = await client.GetAsync("/robots.txt", TestContext.Current.CancellationToken);
        var secondRobotsResponse = await client.GetAsync("/robots.txt", TestContext.Current.CancellationToken);
        var otherResponse = await client.GetAsync("/other", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, firstRobotsResponse.StatusCode);
        Assert.Equal("User-agent: *\nDisallow:\n", (await firstRobotsResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Replace("\r\n", "\n"));
        Assert.Equal(HttpStatusCode.TooManyRequests, secondRobotsResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, otherResponse.StatusCode);
        Assert.Equal("other-response", await otherResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Apply_EndpointSpecificPoliciesToGraphQL_Succeeds()
    {
        using var host = await CreateGraphQLHostAsync(
            [
                CreateEndpointSlidingWindowPolicy("GraphQL", "/api/graphql", 10, 59, 1),
            ],
            TestContext.Current.CancellationToken);

        var client = host.GetTestClient();

        for (var i = 0; i < 10; i++)
        {
            var response = await client.GetAsync("/api/graphql?query=%7Bping%7D", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        var rejectedResponse = await client.GetAsync("/api/graphql?query=%7Bping%7D", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejectedResponse.StatusCode);
    }

    private static async Task<IHost> CreateHostAsync(
        string staticAssetPath,
        Action<RateLimitsOptions> configureRouteLimits,
        IEnumerable<RateLimitPolicy> enabledPolicies,
        CancellationToken cancellationToken)
    {
        var builder = Host.CreateDefaultBuilder()
            .ConfigureWebHostDefaults(webBuilder =>
            {
                webBuilder.UseTestServer();
                webBuilder.ConfigureServices(services =>
                {
                    services.AddRouting();
                    services.AddRateLimiter();
                    services.AddTransient<IConfigureOptions<RateLimiterOptions>, RateLimiterOptionsConfigurations>();
                    services.AddSingleton(CreatePolicyStore(enabledPolicies ?? []));
                    services.AddProblemDetails();
                    services.Configure<ProblemDetailsOptions>(options => options.CustomizeProblemDetails += ApiProblemCodes.Apply);
                    services.AddSingleton(new FixedWindowRateLimiterSource(Mock.Of<IStringLocalizer<FixedWindowRateLimiterSource>>()));
                    services.AddSingleton(new SlidingWindowRateLimiterSource(Mock.Of<IStringLocalizer<SlidingWindowRateLimiterSource>>()));
                    services.AddSingleton(new ConcurrencyRateLimiterSource(Mock.Of<IStringLocalizer<ConcurrencyRateLimiterSource>>()));
                    services.AddSingleton(new TokenBucketRateLimiterSource(Mock.Of<IStringLocalizer<TokenBucketRateLimiterSource>>()));
                    services.AddKeyedSingleton<IRateLimiterSource>(FixedWindowRateLimiterSource.SourceName, static (sp, _) => sp.GetRequiredService<FixedWindowRateLimiterSource>());
                    services.AddKeyedSingleton<IRateLimiterSource>(SlidingWindowRateLimiterSource.SourceName, static (sp, _) => sp.GetRequiredService<SlidingWindowRateLimiterSource>());
                    services.AddKeyedSingleton<IRateLimiterSource>(ConcurrencyRateLimiterSource.SourceName, static (sp, _) => sp.GetRequiredService<ConcurrencyRateLimiterSource>());
                    services.AddKeyedSingleton<IRateLimiterSource>(TokenBucketRateLimiterSource.SourceName, static (sp, _) => sp.GetRequiredService<TokenBucketRateLimiterSource>());

                    if (configureRouteLimits != null)
                    {
                        services.Configure(configureRouteLimits);
                    }
                });

                webBuilder.Configure(app =>
                {
                    app.UseStaticFiles(new StaticFileOptions
                    {
                        FileProvider = new PhysicalFileProvider(staticAssetPath),
                        ContentTypeProvider = new FileExtensionContentTypeProvider(),
                    });

                    app.UseRouting();

                    // Signs in the user named by the test header, like the authentication middleware that runs before the rate limiter.
                    app.Use((context, next) =>
                    {
                        if (context.Request.Headers.TryGetValue(TestUserHeaderName, out var userId))
                        {
                            context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())], "Test"));
                        }

                        return next(context);
                    });

                    app.UseRateLimiter();

                    app.UseEndpoints(endpoints =>
                    {
                        endpoints.MapGet("/tenant/limited", () => Results.Text("tenant-response"))
                            .WithName("TenantLimitedRoute");
                        endpoints.MapGet("/api/limited", () => Results.Text("api-response"));
                        endpoints.MapGet("/tenant/grouped", () => Results.Text("tenant-grouped-response"))
                            .WithName("TenantGroupedRoute")
                            .WithRateLimitGroups("tenant-authentication", "tenant-shared");
                        endpoints.MapGet("/tenant/other", () => Results.Text("other-tenant-response"))
                            .WithName("OtherTenantRoute");
                    });
                });
            });

        return await builder.StartAsync(cancellationToken);
    }

    private static async Task<IHost> CreateSeoHostAsync(
        IEnumerable<RateLimitPolicy> enabledPolicies,
        CancellationToken cancellationToken)
    {
        var seoStartup = new global::OrchardCore.Seo.Startup();
        var builder = Host.CreateDefaultBuilder()
            .ConfigureWebHostDefaults(webBuilder =>
            {
                webBuilder.UseTestServer();
                webBuilder.ConfigureServices(services =>
                {
                    services.AddRouting();
                    services.AddRateLimiter();
                    services.AddTransient<IConfigureOptions<RateLimiterOptions>, RateLimiterOptionsConfigurations>();
                    services.AddSingleton(CreatePolicyStore(enabledPolicies ?? []));
                    services.AddSingleton(new FixedWindowRateLimiterSource(Mock.Of<IStringLocalizer<FixedWindowRateLimiterSource>>()));
                    services.AddSingleton(new SlidingWindowRateLimiterSource(Mock.Of<IStringLocalizer<SlidingWindowRateLimiterSource>>()));
                    services.AddSingleton(new ConcurrencyRateLimiterSource(Mock.Of<IStringLocalizer<ConcurrencyRateLimiterSource>>()));
                    services.AddSingleton(new TokenBucketRateLimiterSource(Mock.Of<IStringLocalizer<TokenBucketRateLimiterSource>>()));
                    services.AddKeyedSingleton<IRateLimiterSource>(FixedWindowRateLimiterSource.SourceName, static (sp, _) => sp.GetRequiredService<FixedWindowRateLimiterSource>());
                    services.AddKeyedSingleton<IRateLimiterSource>(SlidingWindowRateLimiterSource.SourceName, static (sp, _) => sp.GetRequiredService<SlidingWindowRateLimiterSource>());
                    services.AddKeyedSingleton<IRateLimiterSource>(ConcurrencyRateLimiterSource.SourceName, static (sp, _) => sp.GetRequiredService<ConcurrencyRateLimiterSource>());
                    services.AddKeyedSingleton<IRateLimiterSource>(TokenBucketRateLimiterSource.SourceName, static (sp, _) => sp.GetRequiredService<TokenBucketRateLimiterSource>());
                    services.AddSingleton<IStaticFileProvider>(new TestStaticFileProvider());
                    services.AddSingleton<IRobotsHandler>(new TestRobotsHandler());
                    services.AddScoped<IRobotsFileService, RobotsFileService>();
                });

                webBuilder.Configure(app =>
                {
                    app.UseRouting();

                    var routes = (IEndpointRouteBuilder)app.Properties["__EndpointRouteBuilder"];
                    seoStartup.Configure(app, routes, app.ApplicationServices);

                    app.UseRateLimiter();
                    app.UseEndpoints(endpoints =>
                    {
                        endpoints.MapGet("/other", () => Results.Text("other-response"));
                    });
                });
            });

        return await builder.StartAsync(cancellationToken);
    }

    private static async Task<IHost> CreateGraphQLHostAsync(
        IEnumerable<RateLimitPolicy> enabledPolicies,
        CancellationToken cancellationToken)
    {
        var graphQLStartup = new global::OrchardCore.Apis.GraphQL.Startup(Mock.Of<IHostEnvironment>());
        var builder = Host.CreateDefaultBuilder()
            .ConfigureWebHostDefaults(webBuilder =>
            {
                webBuilder.UseTestServer();
                webBuilder.ConfigureServices(services =>
                {
                    services.AddRouting();
                    services.AddRateLimiter();
                    services.AddTransient<IConfigureOptions<RateLimiterOptions>, RateLimiterOptionsConfigurations>();
                    services.AddSingleton(CreatePolicyStore(enabledPolicies ?? []));
                    services.AddSingleton(new FixedWindowRateLimiterSource(Mock.Of<IStringLocalizer<FixedWindowRateLimiterSource>>()));
                    services.AddSingleton(new SlidingWindowRateLimiterSource(Mock.Of<IStringLocalizer<SlidingWindowRateLimiterSource>>()));
                    services.AddSingleton(new ConcurrencyRateLimiterSource(Mock.Of<IStringLocalizer<ConcurrencyRateLimiterSource>>()));
                    services.AddSingleton(new TokenBucketRateLimiterSource(Mock.Of<IStringLocalizer<TokenBucketRateLimiterSource>>()));
                    services.AddKeyedSingleton<IRateLimiterSource>(FixedWindowRateLimiterSource.SourceName, static (sp, _) => sp.GetRequiredService<FixedWindowRateLimiterSource>());
                    services.AddKeyedSingleton<IRateLimiterSource>(SlidingWindowRateLimiterSource.SourceName, static (sp, _) => sp.GetRequiredService<SlidingWindowRateLimiterSource>());
                    services.AddKeyedSingleton<IRateLimiterSource>(ConcurrencyRateLimiterSource.SourceName, static (sp, _) => sp.GetRequiredService<ConcurrencyRateLimiterSource>());
                    services.AddKeyedSingleton<IRateLimiterSource>(TokenBucketRateLimiterSource.SourceName, static (sp, _) => sp.GetRequiredService<TokenBucketRateLimiterSource>());
                    services.AddOptions<GraphQLSettings>();
                    services.AddSingleton<GraphQLMiddleware>();
                    services.AddSingleton(Mock.Of<IDocumentExecuter>());
                    services.AddSingleton(Mock.Of<IGraphQLSerializer>());
                    services.AddSingleton(Mock.Of<IGraphQLTextSerializer>());
                    services.AddSingleton(Mock.Of<ISchemaFactory>());
                    services.AddSingleton(Mock.Of<IDocumentExecutionListener>());
                    services.AddSingleton<IAuthenticationService>(new TestAuthenticationService());
                    services.AddSingleton<IAuthorizationService>(new DenyAllAuthorizationService());
                });

                webBuilder.Configure(app =>
                {
                    app.UseRouting();

                    var routes = (IEndpointRouteBuilder)app.Properties["__EndpointRouteBuilder"];
                    graphQLStartup.Configure(app, routes, app.ApplicationServices);

                    app.UseRateLimiter();
                    app.UseEndpoints(_ => { });
                });
            });

        return await builder.StartAsync(cancellationToken);
    }

    private static Task<HttpResponseMessage> GetAsUserAsync(HttpClient client, string path, string userId)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add(TestUserHeaderName, userId);

        return client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static IRateLimitPolicyStore CreatePolicyStore(IEnumerable<RateLimitPolicy> enabledPolicies)
    {
        var store = new Mock<IRateLimitPolicyStore>();
        store.Setup(x => x.GetAllAsync(PolicyVersion.Enabled)).Returns(() =>
            ValueTask.FromResult<IReadOnlyCollection<RateLimitPolicy>>([.. enabledPolicies.Where(static policy => policy.IsEnabled)]));

        return store.Object;
    }

    private static RateLimitPolicy CreateGlobalFixedWindowPolicy(string name, int permitLimit, int windowSeconds)
    {
        var limiter = CreateFixedWindowLimiter(permitLimit, windowSeconds);

        return new RateLimitPolicy
        {
            Name = name,
            IsEnabled = true,
            EnabledUtc = DateTime.UtcNow,
            Scope = RateLimitPolicyScope.Global,
            Limiters = [limiter],
        };
    }

    private static RateLimitPolicy CreateEndpointFixedWindowPolicy(string name, string path, int permitLimit, int windowSeconds)
    {
        var limiter = CreateFixedWindowLimiter(permitLimit, windowSeconds);

        return new RateLimitPolicy
        {
            Name = name,
            IsEnabled = true,
            EnabledUtc = DateTime.UtcNow,
            Scope = RateLimitPolicyScope.Endpoint,
            Path = path,
            Limiters = [limiter],
        };
    }

    private static RateLimitLimiter CreateFixedWindowLimiter(int permitLimit, int windowSeconds)
    {
        var limiter = new RateLimitLimiter
        {
            Id = IdGenerator.GenerateId(),
            Source = FixedWindowRateLimiterSource.SourceName,
        };

        limiter.Put(new FixedWindowRateLimiterData
        {
            PermitLimit = permitLimit,
            QueueLimit = 0,
            WindowSeconds = windowSeconds,
        });

        return limiter;
    }

    private static RateLimitPolicy CreateEndpointSlidingWindowPolicy(string name, string path, int permitLimit, int windowSeconds, int segmentsPerWindow)
    {
        var limiter = new RateLimitLimiter
        {
            Id = IdGenerator.GenerateId(),
            Source = SlidingWindowRateLimiterSource.SourceName,
        };

        limiter.Put(new SlidingWindowRateLimiterData
        {
            PermitLimit = permitLimit,
            QueueLimit = 0,
            WindowSeconds = windowSeconds,
            SegmentsPerWindow = segmentsPerWindow,
        });

        return new RateLimitPolicy
        {
            Name = name,
            IsEnabled = true,
            EnabledUtc = DateTime.UtcNow,
            Scope = RateLimitPolicyScope.Endpoint,
            Path = path,
            Limiters = [limiter],
        };
    }

    private sealed class TestAuthenticationService : IAuthenticationService
    {
        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string scheme)
            => Task.FromResult(AuthenticateResult.NoResult());

        public Task ChallengeAsync(HttpContext context, string scheme, AuthenticationProperties properties)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        public Task ForbidAsync(HttpContext context, string scheme, AuthenticationProperties properties)
            => Task.CompletedTask;

        public Task SignInAsync(HttpContext context, string scheme, ClaimsPrincipal principal, AuthenticationProperties properties)
            => Task.CompletedTask;

        public Task SignOutAsync(HttpContext context, string scheme, AuthenticationProperties properties)
            => Task.CompletedTask;
    }

    private sealed class DenyAllAuthorizationService : IAuthorizationService
    {
        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object resource, IEnumerable<IAuthorizationRequirement> requirements)
            => Task.FromResult(AuthorizationResult.Failed());

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object resource, string policyName)
            => Task.FromResult(AuthorizationResult.Failed());
    }

    private sealed class StaticAssetDirectory : IDisposable
    {
        public StaticAssetDirectory()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), System.IO.Path.GetRandomFileName());
            Directory.CreateDirectory(Path);
            File.WriteAllText(System.IO.Path.Combine(Path, "asset.txt"), "static-asset");
        }

        public string Path { get; }

        public void Dispose()
        {
            if (Directory.Exists(Path))
            {
                Directory.Delete(Path, recursive: true);
            }
        }
    }

    private sealed class TestStaticFileProvider : IStaticFileProvider
    {
        public IDirectoryContents GetDirectoryContents(string subpath) => NotFoundDirectoryContents.Singleton;

        public IFileInfo GetFileInfo(string subpath) => new NotFoundFileInfo(subpath);

        public IChangeToken Watch(string filter) => NullChangeToken.Singleton;
    }

    private sealed class TestRobotsHandler : IRobotsHandler
    {
        public Task BuildAsync(RobotsBuilder builder)
        {
            builder.ForAllUserAgents().Disallow(string.Empty);

            return Task.CompletedTask;
        }
    }
}
