using OrchardCore.Environment.Shell;
using OrchardCore.ResourceManagement;
using OrchardCore.Resources;
using OrchardCore.Settings;
using OrchardCore.Tests.Stubs;

namespace OrchardCore.Tests.Modules.OrchardCore.Resources;

public class ResourceManagementOptionsConfigurationTests
{
    [Fact]
    public void Configure_ResourceOptionsChanged_AppliesCurrentValues()
    {
        var resourceOptions = new StaticOptionsMonitor<ResourceOptions>(new ResourceOptions());
        var configuration = CreateConfiguration(new HttpContextAccessor(), resourceOptions: resourceOptions);

        Assert.False(Configure(configuration).UseCdn);

        resourceOptions.CurrentValue = new ResourceOptions
        {
            UseCdn = true,
            CdnBaseUrl = "https://cdn.example.com",
        };

        var options = Configure(configuration);

        Assert.True(options.UseCdn);
        Assert.Equal("https://cdn.example.com", options.CdnBaseUrl);
    }

    [Fact]
    public void Configure_RebuiltOutsideOfRequest_KeepsPathBaseOfFirstRequest()
    {
        var httpContextAccessor = new HttpContextAccessor { HttpContext = CreateHttpContext("/virtual/tenant") };
        var configuration = CreateConfiguration(httpContextAccessor, "tenant");

        Assert.Equal("/virtual/tenant", Configure(configuration).ContentBasePath);

        httpContextAccessor.HttpContext = null;

        Assert.Equal("/virtual/tenant", Configure(configuration).ContentBasePath);
    }

    [Fact]
    public void Configure_RebuiltFromBackgroundTask_KeepsPathBaseOfFirstRequest()
    {
        var httpContextAccessor = new HttpContextAccessor { HttpContext = CreateHttpContext("/virtual/tenant") };
        var configuration = CreateConfiguration(httpContextAccessor, "tenant");

        Assert.Equal("/virtual/tenant", Configure(configuration).ContentBasePath);

        httpContextAccessor.HttpContext = CreateHttpContext("/tenant", isBackground: true);

        Assert.Equal("/virtual/tenant", Configure(configuration).ContentBasePath);
    }

    [Theory]
    [InlineData("tenant", "/tenant")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Configure_NoRequestYet_UsesTenantPrefix(string requestUrlPrefix, string expected)
    {
        var configuration = CreateConfiguration(new HttpContextAccessor(), requestUrlPrefix);

        Assert.Equal(expected, Configure(configuration).ContentBasePath);
    }

    private static ResourceManagementOptions Configure(ResourceManagementOptionsConfiguration configuration)
    {
        var options = new ResourceManagementOptions();

        configuration.Configure(options);

        return options;
    }

    private static ResourceManagementOptionsConfiguration CreateConfiguration(
        IHttpContextAccessor httpContextAccessor,
        string requestUrlPrefix = null,
        IOptionsMonitor<ResourceOptions> resourceOptions = null)
        => new(
            resourceOptions ?? new StaticOptionsMonitor<ResourceOptions>(new ResourceOptions()),
            Mock.Of<IHostEnvironment>(),
            httpContextAccessor,
            new ShellSettings { RequestUrlPrefix = requestUrlPrefix });

    private static DefaultHttpContext CreateHttpContext(string pathBase, bool isBackground = false)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.PathBase = pathBase;

        if (isBackground)
        {
            httpContext.Items["IsBackground"] = true;
        }

        return httpContext;
    }
}
