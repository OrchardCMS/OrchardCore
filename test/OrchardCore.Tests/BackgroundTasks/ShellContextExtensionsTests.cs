using OrchardCore.BackgroundTasks;

namespace OrchardCore.Tests.BackgroundTasks;

public class ShellContextExtensionsTests
{
    [Theory]
    [InlineData("http://example.com:8080", "http", "example.com:8080", "/tenant")]
    [InlineData("https://example.com/", "https", "example.com:443", "/tenant")]
    [InlineData("https://example.com/foo/", "https", "example.com:443", "/foo")]
    public void SetBaseUrl_HttpUrl_UpdatesRequest(string baseUrl, string scheme, string host, string pathBase)
    {
        var context = CreateHttpContext();

        context.SetBaseUrl(baseUrl);

        Assert.Equal(scheme, context.Request.Scheme);
        Assert.Equal(host, context.Request.Host.Value);
        Assert.Equal(pathBase, context.Request.PathBase.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("www.example.com")]
    [InlineData("example.com:8080")]
    [InlineData("/path")]
    [InlineData("file:///path")]
    [InlineData("ftp://example.com")]
    public void SetBaseUrl_NotAnHttpUrl_KeepsRequest(string baseUrl)
    {
        var context = CreateHttpContext();

        context.SetBaseUrl(baseUrl);

        Assert.Equal("https", context.Request.Scheme);
        Assert.Equal("localhost", context.Request.Host.Value);
        Assert.Equal("/tenant", context.Request.PathBase.Value);
    }

    private static DefaultHttpContext CreateHttpContext()
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = "https";
        context.Request.Host = new HostString("localhost");
        context.Request.PathBase = "/tenant";

        return context;
    }
}
