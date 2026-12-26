using System.Collections.Concurrent;
using System.Net;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Builders;
using OrchardCore.Environment.Shell.Configuration;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Workflows.Activities;
using OrchardCore.Workflows.Http.Activities;
using OrchardCore.Workflows.Http.Models;
using OrchardCore.Workflows.Models;
using OrchardCore.Workflows.Services;

namespace OrchardCore.Tests.Modules.OrchardCore.Workflows.Http;

public class HttpRequestTaskAllowedHostsTests
{
    private const string Section = "OrchardCore_Workflows:HttpRequestTask:AllowedHosts";

    [Theory]
    // Names.
    [InlineData("api.example.com", "https://api.example.com/items", true)]
    [InlineData("api.example.com", "https://API.Example.COM/items", true)]
    [InlineData("API.Example.COM", "https://api.example.com/items", true)]
    [InlineData("api.example.com", "https://api.example.com./items", true)]
    [InlineData("api.example.com.", "https://api.example.com/items", true)]
    [InlineData(" api.example.com ", "https://api.example.com/items", true)]
    [InlineData("api.example.com", "https://example.com/items", false)]
    [InlineData("api.example.com", "https://api.example.com.evil.com/items", false)]
    [InlineData("api.example.com", "https://evil.com/api.example.com", false)]
    [InlineData("api.example.com", "https://evil.com?api.example.com", false)]
    [InlineData("api.example.com", "https://evil.com#api.example.com", false)]
    [InlineData("api.example.com", "https://api.example.com@evil.com/items", false)]
    [InlineData("api.example.com", "https://api.example.com%40evil.com/items", false)]
    [InlineData("api.example.com", @"https://evil.com\@api.example.com/items", false)]
    // Ports.
    [InlineData("api.example.com", "https://api.example.com:8443/items", true)]
    [InlineData("api.example.com:8443", "https://api.example.com:8443/items", true)]
    [InlineData("api.example.com:8443", "https://api.example.com/items", false)]
    [InlineData("api.example.com:443", "https://api.example.com/items", true)]
    [InlineData("api.example.com:443", "http://api.example.com/items", false)]
    [InlineData("api.example.com:80", "http://api.example.com/items", true)]
    [InlineData("api.example.com:80", "https://api.example.com/items", false)]
    // Subdomains.
    [InlineData("*.example.com", "https://api.example.com/items", true)]
    [InlineData("*.example.com", "https://v1.API.example.com./items", true)]
    [InlineData("*.example.com", "https://example.com/items", false)]
    [InlineData("*.example.com", "https://badexample.com/items", false)]
    [InlineData("*.example.com", "https://api.example.com.evil.com/items", false)]
    [InlineData("*.example.com:8443", "https://api.example.com:8443/items", true)]
    [InlineData("*.example.com:8443", "https://api.example.com/items", false)]
    // Internationalized names.
    [InlineData("münchen.example", "https://xn--mnchen-3ya.example/", true)]
    [InlineData("xn--mnchen-3ya.example", "https://MÜNCHEN.example/", true)]
    [InlineData("*.münchen.example", "https://api.xn--mnchen-3ya.example/", true)]
    [InlineData("example.com", "https://exаmple.com/", false)] // A Cyrillic 'а'.
    // IP addresses.
    [InlineData("127.0.0.1", "http://127.0.0.1:5000/", true)]
    [InlineData("127.0.0.1", "http://2130706433/", true)]
    [InlineData("127.0.0.1", "http://0x7f.0.0.1/", true)]
    [InlineData("127.0.0.1", "http://[::ffff:127.0.0.1]/", true)]
    [InlineData("[::1]", "http://[::1]:5000/", true)]
    [InlineData("[::1]:5000", "http://[0:0:0:0:0:0:0:1]:5000/", true)]
    [InlineData("[::1]:5000", "http://[::1]:5001/", false)]
    [InlineData("localhost", "http://127.0.0.1/", false)]
    [InlineData("127.0.0.1", "http://localhost/", false)]
    [InlineData("api.example.com", "http://169.254.169.254/", false)]
    [InlineData("api.example.com", "http://2852039166/", false)]
    // Entries that aren't a host don't allow any.
    [InlineData("*", "https://api.example.com/", false)]
    [InlineData("*.*.com", "https://api.example.com/", false)]
    [InlineData("api.*.com", "https://api.example.com/", false)]
    [InlineData("*.0.0.1", "http://127.0.0.1/", false)]
    [InlineData("*example.com", "https://api.example.com/", false)]
    [InlineData("https://api.example.com", "https://api.example.com/", false)]
    [InlineData("api.example.com/items", "https://api.example.com/items", false)]
    [InlineData("user@api.example.com", "https://api.example.com/", false)]
    [InlineData("", "https://api.example.com/", false)]
    public async Task ExecuteAsync_AllowedHosts_OnlySendsToThem(string allowedHost, string url, bool isAllowed)
    {
        // Arrange
        var handler = new RecordingHandler();
        await using var services = CreateServices(new() { [$"{Section}:0"] = allowedHost }, handler);

        // Act & Assert
        await AssertSentAsync(services, handler, url, headers: null, isAllowed);
    }

    [Theory]
    [InlineData("api.example.com", true)]
    [InlineData("API.example.com.", true)]
    [InlineData("api.example.com:8080", true)]
    [InlineData("other.example.com:81", true)]
    [InlineData("other.example.com", false)]
    [InlineData("internal.example.com", false)]
    [InlineData("api.example.com@internal.example.com", false)]
    [InlineData("internal.example.com/api.example.com", false)]
    [InlineData("api.example.com, internal.example.com", false)]
    [InlineData("api.example.com\nHost: internal.example.com", false)]
    [InlineData("internal.example.com\nhost: api.example.com", false)]
    [InlineData("", false)]
    public async Task ExecuteAsync_HostHeader_MustNameAnAllowedHost(string hostHeader, bool isAllowed)
    {
        // Arrange
        var handler = new RecordingHandler();
        await using var services = CreateServices(new() { [$"{Section}:0"] = "api.example.com", [$"{Section}:1"] = "other.example.com:81" }, handler);

        // Act & Assert
        await AssertSentAsync(services, handler, "http://api.example.com/", $"X-Value: 1\nHost: {hostHeader}", isAllowed);
    }

    [Fact]
    public async Task ExecuteAsync_HostHeaderWithoutAllowedHosts_IsSent()
    {
        // Arrange
        await using var server = await TestServer.StartAsync();
        await using var services = CreateServices([]);

        // Act
        await ExecuteAsync(services, server.Url("/"), "Host: internal.example.com");

        // Assert
        Assert.Equal("internal.example.com", Assert.Single(server.Requests).Host);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task ExecuteAsync_WithoutAllowedHosts_SendsToAnyHostAndFollowsRedirects(string allowedHosts)
    {
        // Arrange
        await using var server = await TestServer.StartAsync();
        await using var otherServer = await TestServer.StartAsync();
        await using var services = CreateServices(allowedHosts is null ? [] : new() { [Section] = allowedHosts });

        // Act
        var result = await ExecuteAsync(services, server.RedirectUrl(otherServer.Url("/target")));

        // Assert
        Assert.Single(server.Requests);
        Assert.Equal("/target", Assert.Single(otherServer.Requests).Path);
        Assert.Equal("200", Assert.Single(result.Outcomes));
    }

    [Theory]
    [InlineData(false, "")]
    [InlineData(true, HttpRequestTask.HttpClientName)]
    public async Task ExecuteAsync_AllowedHosts_SelectTheHttpClient(bool isRestricted, string expectedName)
    {
        // Arrange
        string name = null;
        var httpClientFactory = new Mock<IHttpClientFactory>();
        httpClientFactory
            .Setup(factory => factory.CreateClient(It.IsAny<string>()))
            .Returns((string clientName) =>
            {
                name = clientName;

                return new HttpClient(new RecordingHandler());
            });

        // Act
        await ExecuteAsync(
            httpClientFactory.Object,
            Options.Create(new HttpRequestTaskOptions { AllowedHosts = isRestricted ? ["example.com"] : null }),
            "https://example.com/");

        // Assert
        Assert.Equal(expectedName, name);
    }

    [Theory]
    [InlineData(300)]
    [InlineData(301)]
    [InlineData(302)]
    [InlineData(303)]
    [InlineData(307)]
    [InlineData(308)]
    public async Task ExecuteAsync_RedirectToAnotherHost_IsNotFollowed(int statusCode)
    {
        // Arrange
        await using var server = await TestServer.StartAsync();
        await using var otherServer = await TestServer.StartAsync();
        await using var services = CreateServices(new() { [$"{Section}:0"] = server.Authority });

        // Act & Assert
        await Assert.ThrowsAsync<HttpRequestException>(() => ExecuteAsync(services, server.RedirectUrl(otherServer.Url("/target"), statusCode)));

        Assert.Single(server.Requests);
        Assert.Empty(otherServer.Requests);
        AssertRejectionIsLogged(services);
    }

    [Fact]
    public async Task ExecuteAsync_SecondRedirectToAnotherHost_IsNotFollowed()
    {
        // Arrange
        await using var server = await TestServer.StartAsync();
        await using var otherServer = await TestServer.StartAsync();
        await using var services = CreateServices(new() { [$"{Section}:0"] = server.Authority });

        // Act & Assert
        await Assert.ThrowsAsync<HttpRequestException>(() => ExecuteAsync(services, server.RedirectUrl(server.RedirectUrl(otherServer.Url("/target")))));

        Assert.Equal(2, server.Requests.Count);
        Assert.Empty(otherServer.Requests);
    }

    [Fact]
    public async Task ExecuteAsync_ClientConfiguredWithAutoRedirect_RedirectToAnotherHostIsNotFollowed()
    {
        // Arrange
        await using var server = await TestServer.StartAsync();
        await using var otherServer = await TestServer.StartAsync();
        await using var services = CreateServices(
            new() { [$"{Section}:0"] = server.Authority },
            new SocketsHttpHandler { AllowAutoRedirect = true });

        // Act & Assert
        await Assert.ThrowsAsync<HttpRequestException>(() => ExecuteAsync(services, server.RedirectUrl(otherServer.Url("/target"))));

        Assert.Empty(otherServer.Requests);
    }

    [Theory]
    [InlineData(301, "GET", "")]
    [InlineData(302, "GET", "")]
    [InlineData(303, "GET", "")]
    [InlineData(307, "POST", "{}")]
    [InlineData(308, "POST", "{}")]
    public async Task ExecuteAsync_RedirectToAllowedHost_IsFollowedAsWithoutAllowedHosts(int statusCode, string expectedMethod, string expectedBody)
    {
        // Arrange
        await using var server = await TestServer.StartAsync();
        await using var otherServer = await TestServer.StartAsync();

        // Act
        foreach (var isRestricted in new[] { false, true })
        {
            await using var services = CreateServices(isRestricted
                ? new() { [$"{Section}:0"] = server.Authority, [$"{Section}:1"] = otherServer.Authority }
                : []);

            await ExecuteAsync(services, server.RedirectUrl(otherServer.Url("/target?a=b"), statusCode), "Authorization: Bearer 123\nX-Value: 1", HttpMethods.Post);
        }

        // Assert
        Assert.Equal(2, otherServer.Requests.Count);
        Assert.All(otherServer.Requests, request =>
        {
            Assert.Equal(expectedMethod, request.Method);
            Assert.Equal("/target?a=b", request.Path);
            Assert.Equal(expectedBody, request.Body);
            Assert.Equal("1", request.CustomHeader);
            Assert.Empty(request.Authorization);
        });
    }

    [Fact]
    public async Task ExecuteAsync_RelativeRedirect_IsFollowed()
    {
        // Arrange
        await using var server = await TestServer.StartAsync();
        await using var services = CreateServices(new() { [$"{Section}:0"] = server.Authority });

        // Act
        await ExecuteAsync(services, server.RedirectUrl("/target"));

        // Assert
        Assert.Equal("/target", server.Requests.Last().Path);
    }

    [Fact]
    public async Task ExecuteAsync_EndlessRedirects_ReturnsTheLastRedirect()
    {
        // Arrange
        await using var server = await TestServer.StartAsync();
        await using var services = CreateServices(new() { [$"{Section}:0"] = server.Authority });

        // Act
        var result = await ExecuteAsync(services, server.Url("/loop"));

        // Assert
        Assert.Equal(51, server.Requests.Count);
        Assert.Equal("UnhandledHttpStatus", Assert.Single(result.Outcomes));
    }

    [Theory]
    [InlineData("OrchardCore_Workflows:HttpRequestTask:AllowedHosts:0", "api.example.com")]
    [InlineData("OrchardCore_Workflows:HttpRequestTask:AllowedHosts", "api.example.com")]
    [InlineData("OrchardCore_Workflows:HttpRequestTask:AllowedHosts", "other.example.com; api.example.com")]
    public async Task Configuration_SupportedFormats_RestrictTheHosts(string key, string value)
    {
        // Arrange
        var handler = new RecordingHandler();
        await using var services = CreateServices(new() { [key] = value }, handler);

        // Act & Assert
        await AssertSentAsync(services, handler, "https://evil.com/", headers: null, isAllowed: false);
        await AssertSentAsync(services, handler, "https://api.example.com/", headers: null, isAllowed: true);
    }

    [Fact]
    public async Task ActivatorUtilities_AllowedHosts_AreEnforced()
    {
        // Arrange
        await using var services = CreateServices(new() { [$"{Section}:0"] = "api.example.com" });

        // The activity library creates the task this way, which requires a single preferred constructor.
        var task = ActivatorUtilities.CreateInstance<HttpRequestTask>(
            services,
            CreateEvaluator(),
            UrlEncoder.Default,
            Mock.Of<IStringLocalizer<HttpRequestTask>>());

        // Act & Assert
        await Assert.ThrowsAsync<HttpRequestException>(() => ExecuteAsync(task, "https://evil.com/"));

        AssertRejectionIsLogged(services);
    }

    // A module compiled against 3.0.1, such as one with an activity that derives from the task, uses this constructor.
    [Fact]
    public async Task CompatibilityConstructor_AllowedHosts_AreEnforced()
    {
        // Arrange
        await using var services = CreateServices(new() { [$"{Section}:0"] = "api.example.com" });
        await using var scope = new ShellScope(new ShellContext { Settings = new ShellSettings { Name = "Test" }, ServiceProvider = services });

        await scope.UsingServiceScopeAsync(async shellScope =>
        {
            var task = CreateTaskWithoutOptions(shellScope.ServiceProvider);

            // Act & Assert
            await Assert.ThrowsAsync<HttpRequestException>(() => ExecuteAsync(task, "https://evil.com/"));
        });

        AssertRejectionIsLogged(services);
    }

    // The options can't be resolved without a shell scope, so the client applies the ones of its tenant.
    [Fact]
    public async Task CompatibilityConstructorWithoutShellScope_AllowedHosts_AreEnforced()
    {
        // Arrange
        await using var server = await TestServer.StartAsync();
        await using var services = CreateServices(new() { [$"{Section}:0"] = "api.example.com" });
        var task = CreateTaskWithoutOptions(services);

        // Act & Assert
        await Assert.ThrowsAsync<HttpRequestException>(() => ExecuteAsync(task, server.Url("/")));

        Assert.Empty(server.Requests);
        AssertRejectionIsLogged(services);
    }

    [Fact]
    public async Task CompatibilityConstructorWithoutShellScope_NoAllowedHosts_SendsTheRequest()
    {
        // Arrange
        await using var server = await TestServer.StartAsync();
        await using var services = CreateServices([]);
        var task = CreateTaskWithoutOptions(services);

        // Act
        await ExecuteAsync(task, server.RedirectUrl("/target"));

        // Assert
        Assert.Equal("/target", server.Requests.Last().Path);
    }

    [Theory]
    [InlineData("""[ "api.example.com", "*.example.org" ]""", new[] { "api.example.com", "*.example.org" })]
    [InlineData("""[ "", null ]""", new[] { "", "" })]
    [InlineData("""[ " " ]""", new[] { " " })]
    [InlineData("\"api.example.com;*.example.org\"", new[] { "api.example.com", "*.example.org" })]
    [InlineData("\";\"", new[] { "", "" })]
    [InlineData("[]", new string[0])]
    [InlineData("\" \"", new[] { " " })]
    [InlineData("\"\"", new string[0])]
    [InlineData("null", new string[0])]
    public async Task Configuration_Json_KeepsEveryEntry(string json, string[] expected)
    {
        // Arrange
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes($$"""{ "OrchardCore_Workflows": { "HttpRequestTask": { "AllowedHosts": {{json}} } } }"""));
        await using var services = CreateServicesFrom(new ConfigurationBuilder().AddJsonStream(stream).Build());

        // Act
        var options = services.GetRequiredService<IOptions<HttpRequestTaskOptions>>().Value;

        // Assert
        Assert.Equal(expected, options.AllowedHosts);
    }

    private static async Task AssertSentAsync(ServiceProvider services, RecordingHandler handler, string url, string headers, bool isAllowed)
    {
        if (isAllowed)
        {
            await ExecuteAsync(services, url, headers);

            Assert.Single(handler.Requests);
        }
        else
        {
            // A URL that isn't valid isn't sent either, whether the hosts are restricted or not.
            var exception = await Assert.ThrowsAnyAsync<Exception>(() => ExecuteAsync(services, url, headers));

            Assert.Empty(handler.Requests);

            if (exception is not UriFormatException)
            {
                Assert.IsType<HttpRequestException>(exception);
                AssertRejectionIsLogged(services);
            }
        }
    }

    private static void AssertRejectionIsLogged(ServiceProvider services)
    {
        Assert.Contains(services.GetRequiredService<RecordingLoggerProvider>().Warnings, message => message.StartsWith("The HTTP Request task didn't send a request to", StringComparison.Ordinal));
    }

    private static ServiceProvider CreateServices(Dictionary<string, string> configuration, HttpMessageHandler primaryHandler = null)
        => CreateServicesFrom(new ConfigurationBuilder().AddInMemoryCollection(configuration).Build(), primaryHandler);

    private static ServiceProvider CreateServicesFrom(IConfigurationRoot configuration, HttpMessageHandler primaryHandler = null)
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddSingleton<RecordingLoggerProvider>();
        services.AddSingleton<ILoggerProvider>(serviceProvider => serviceProvider.GetRequiredService<RecordingLoggerProvider>());
        var shellConfiguration = new ShellConfiguration(configuration);
        services.AddSingleton<IShellConfiguration>(shellConfiguration);

        // The hosts are also restricted when the 'OrchardCore.Workflows.Http' feature is disabled, for the activities of other
        // features that derive from the task.
        new global::OrchardCore.Workflows.Startup(shellConfiguration).ConfigureServices(services);

        if (primaryHandler is not null)
        {
            services.AddHttpClient(HttpRequestTask.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => primaryHandler);
        }

        return services.BuildServiceProvider();
    }

    private static Task<ActivityExecutionResult> ExecuteAsync(ServiceProvider services, string url, string headers = null, string method = "GET")
    {
        return ExecuteAsync(
            services.GetRequiredService<IHttpClientFactory>(),
            services.GetRequiredService<IOptions<HttpRequestTaskOptions>>(),
            url,
            headers,
            method);
    }

    private static async Task<ActivityExecutionResult> ExecuteAsync(
        IHttpClientFactory httpClientFactory,
        IOptions<HttpRequestTaskOptions> options,
        string url,
        string headers = null,
        string method = "GET")
    {
        var task = new HttpRequestTask(
            CreateEvaluator(),
            UrlEncoder.Default,
            httpClientFactory,
            options,
            Mock.Of<IStringLocalizer<HttpRequestTask>>());

        return await ExecuteAsync(task, url, headers, method);
    }

    private static HttpRequestTask CreateTaskWithoutOptions(IServiceProvider services)
        => new(
            CreateEvaluator(),
            UrlEncoder.Default,
            services.GetRequiredService<IHttpClientFactory>(),
            Mock.Of<IStringLocalizer<HttpRequestTask>>());

    private static IWorkflowExpressionEvaluator CreateEvaluator()
    {
        var evaluator = new Mock<IWorkflowExpressionEvaluator>();
        evaluator
            .Setup(e => e.EvaluateAsync(It.IsAny<WorkflowExpression<string>>(), It.IsAny<WorkflowExecutionContext>(), It.IsAny<TextEncoder>()))
            .ReturnsAsync((WorkflowExpression<string> expression, WorkflowExecutionContext _, TextEncoder _) => expression.Expression);

        return evaluator.Object;
    }

    private static async Task<ActivityExecutionResult> ExecuteAsync(HttpRequestTask task, string url, string headers = null, string method = "GET")
    {
        task.Url = new WorkflowExpression<string>(url);
        task.Headers = new WorkflowExpression<string>(headers);
        task.HttpMethod = method;
        task.Body = new WorkflowExpression<string>("{}");

        using var workflowContext = new WorkflowExecutionContext(
            new WorkflowType(),
            new Workflow { WorkflowId = IdGenerator.GenerateId() },
            new Dictionary<string, object>(),
            new Dictionary<string, object>(),
            new Dictionary<string, object>(),
            [],
            default,
            []);

        return await task.ExecuteAsync(workflowContext, Mock.Of<ActivityContext>());
    }

    private sealed class RecordingHandler : HttpClientHandler
    {
        public List<Uri> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request.RequestUri);

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(string.Empty) });
        }
    }

    private sealed class RecordingLoggerProvider : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<string> Warnings { get; } = [];

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable BeginScope<TState>(TState state) => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel == LogLevel.Warning;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
        {
            if (IsEnabled(logLevel))
            {
                Warnings.Enqueue(formatter(state, exception));
            }
        }

        public void Dispose()
        {
        }
    }

    private sealed record ReceivedRequest(string Method, string Host, string Path, string CustomHeader, string Authorization, string Body);

    /// <summary>
    /// A server listening on a free port of the loopback address, since only a real handler follows redirects.
    /// </summary>
    private sealed class TestServer : IAsyncDisposable
    {
        private readonly WebApplication _app;

        private TestServer(WebApplication app)
        {
            _app = app;
        }

        public ConcurrentQueue<ReceivedRequest> Requests { get; } = [];

        public string Authority => new Uri(_app.Urls.Single()).Authority;

        public string Url(string path) => $"http://{Authority}{path}";

        public string RedirectUrl(string location, int statusCode = 302)
            => Url($"/redirect?status={statusCode}&location={Uri.EscapeDataString(location)}");

        public static async Task<TestServer> StartAsync()
        {
            var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
            builder.WebHost.UseKestrelCore().UseUrls("http://127.0.0.1:0");

            var server = new TestServer(builder.Build());
            server._app.Run(server.ProcessAsync);

            await server._app.StartAsync(TestContext.Current.CancellationToken);

            return server;
        }

        public ValueTask DisposeAsync() => _app.DisposeAsync();

        private async Task ProcessAsync(HttpContext context)
        {
            var request = context.Request;
            using var reader = new StreamReader(request.Body);

            Requests.Enqueue(new ReceivedRequest(
                request.Method,
                request.Host.Value,
                request.Path + request.QueryString,
                request.Headers["X-Value"].ToString().Trim(),
                request.Headers.Authorization.ToString(),
                await reader.ReadToEndAsync(context.RequestAborted)));

            if (request.Path == "/redirect")
            {
                context.Response.StatusCode = int.Parse(request.Query["status"]);
                context.Response.Headers.Location = request.Query["location"];
            }
            else if (request.Path == "/loop")
            {
                context.Response.StatusCode = StatusCodes.Status302Found;
                context.Response.Headers.Location = "/loop";
            }
        }
    }
}
