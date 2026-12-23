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

            ClearResponse(httpContext.Response);
            httpContext.Response.ContentType = MediaTypeNames.Text.Plain;

            if (robotsFile.IsStaticFile)
            {
                // The static files middleware doesn't serve a request that is routed to an endpoint, so the endpoint
                // serves the static file itself.
                if (robotsFile.StaticFile.Length >= 0)
                {
                    httpContext.Response.ContentLength = robotsFile.StaticFile.Length;
                }

                await httpContext.Response.SendFileAsync(robotsFile.StaticFile, httpContext.RequestAborted);

                return;
            }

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
