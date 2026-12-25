using Microsoft.AspNetCore.Http;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Builders;
using OrchardCore.Modules;

namespace OrchardCore.BackgroundTasks;

public static class ShellContextExtensions
{
    private const string Localhost = "localhost";

    public static HttpContext CreateHttpContext(this ShellContext shell)
    {
        var context = CreateHttpContext(shell.Settings);
        context.Features.Set(new ShellContextFeature
        {
            ShellContext = shell,
            OriginalPathBase = PathString.Empty,
            OriginalPath = "/",
        });

        return context;
    }

    /// <summary>
    /// Makes the context of a background task or job use the base URL of the site, if it has one, so the links that
    /// are created in the background, such as the links of an email, point to the site as when they come from a request.
    /// </summary>
    /// <param name="context">The context created with <see cref="CreateHttpContext(ShellContext)"/>.</param>
    /// <param name="baseUrl">The base URL of the site. It is ignored when it isn't an absolute HTTP or HTTPS URL.</param>
    public static void SetBaseUrl(this HttpContext context, string baseUrl)
    {
        ArgumentNullException.ThrowIfNull(context);

        // The base URL is stored as it was set. A value without a scheme can still be parsed as an absolute URI that has
        // no host, like 'example.com:8080', or '/path' on Linux.
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return;
        }

        context.Request.Scheme = uri.Scheme;
        context.Request.Host = new HostString(uri.Host, uri.Port);

        // Set the PathBase only if it's not just "/". Otherwise, the original path base is kept, which may
        // contain the RequestUrlPrefix if any.
        if (uri.AbsolutePath != "/")
        {
            context.Request.PathBase = uri.AbsolutePath.TrimEnd('/');
        }

        if (!string.IsNullOrWhiteSpace(uri.Query))
        {
            context.Request.QueryString = new QueryString(uri.Query);
        }
    }

    private static HttpContext CreateHttpContext(ShellSettings settings)
    {
        var context = new DefaultHttpContext().UseShellScopeServices();

        context.Request.Scheme = "https";
        var urlHost = settings.RequestUrlHosts.FirstOrDefault();
        context.Request.Host = new HostString(urlHost ?? Localhost);

        context.Request.PathBase = PathString.Empty;
        if (!string.IsNullOrWhiteSpace(settings.RequestUrlPrefix))
        {
            context.Request.PathBase = $"/{settings.RequestUrlPrefix}";
        }

        context.Request.Path = "/";
        context.Items["IsBackground"] = true;

        return context;
    }
}
