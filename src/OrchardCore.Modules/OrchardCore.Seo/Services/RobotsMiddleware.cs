using System.Net;
using System.Net.Mime;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace OrchardCore.Seo.Services;

public sealed class RobotsMiddleware
{
    private readonly RequestDelegate _next;

    public RobotsMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task Invoke(HttpContext httpContext, IRobotsFileService robotsFileService)
    {
        if (httpContext.Request.Path.StartsWithSegments("/" + SeoConstants.RobotsFileName))
        {
            var robotsFile = await robotsFileService.GetAsync();

            if (robotsFile.IsStaticFile)
            {
                // At this point we know that a robots.txt file exists as a static file.
                // Let the static file provider handle it.
                await _next(httpContext);

                return;
            }

            ClearResponse(httpContext.Response);
            httpContext.Response.ContentType = MediaTypeNames.Text.Plain;
            await httpContext.Response.WriteAsync(robotsFile.Content, httpContext.RequestAborted);

            return;
        }

        await _next(httpContext);
    }

    /// <summary>
    /// Resets the <paramref name="response"/> status and body. Similar to <see cref="ResponseExtensions.Clear"/>, but
    /// doesn't clear <see cref="HttpResponse.Headers"/> so headers added by other middlewares can persist.
    /// </summary>
    private static void ClearResponse(HttpResponse response)
    {
        response.StatusCode = (int)HttpStatusCode.OK;
        response.HttpContext.Features.GetRequiredFeature<IHttpResponseFeature>().ReasonPhrase = null;

        if (response.Body.CanSeek)
        {
            response.Body.SetLength(0);
        }
    }
}
