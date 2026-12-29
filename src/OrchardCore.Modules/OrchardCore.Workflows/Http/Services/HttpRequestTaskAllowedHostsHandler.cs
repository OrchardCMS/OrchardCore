using System.Net;
using Microsoft.Extensions.Logging;

namespace OrchardCore.Workflows.Http.Services;

/// <summary>
/// Sends a request only when its host is allowed, and follows its redirects itself to check the host of each one before it's
/// followed. The automatic redirects of the primary handler must be disabled, see <see cref="DisableAutoRedirect"/>.
/// </summary>
internal sealed class HttpRequestTaskAllowedHostsHandler : DelegatingHandler
{
    // The default value of 'SocketsHttpHandler.MaxAutomaticRedirections'.
    private const int MaxRedirects = 50;

    private readonly HttpRequestTaskAllowedHosts _allowedHosts;
    private readonly ILogger _logger;

    public HttpRequestTaskAllowedHostsHandler(
        HttpRequestTaskAllowedHosts allowedHosts,
        ILogger<HttpRequestTaskAllowedHostsHandler> logger)
    {
        _allowedHosts = allowedHosts;
        _logger = logger;
    }

    public static void DisableAutoRedirect(HttpMessageHandler primaryHandler)
    {
        // A handler that already sent a request can't be changed, even to the same value.
        switch (primaryHandler)
        {
            case SocketsHttpHandler socketsHandler:
                if (socketsHandler.AllowAutoRedirect)
                {
                    socketsHandler.AllowAutoRedirect = false;
                }

                break;

            case HttpClientHandler clientHandler:
                if (clientHandler.AllowAutoRedirect)
                {
                    clientHandler.AllowAutoRedirect = false;
                }

                break;

            default:
                throw new InvalidOperationException($"The allowed hosts of the HTTP Request task can't be enforced with the primary handler '{primaryHandler?.GetType().FullName}', as its automatic redirects can't be disabled. Use a '{nameof(SocketsHttpHandler)}' or an '{nameof(HttpClientHandler)}'.");
        }
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        EnsureAllowed(request, isRedirect: false);

        var response = await base.SendAsync(request, cancellationToken);

        // Redirects are followed the way 'SocketsHttpHandler' does. After a redirect, it also stops using the credentials that
        // aren't in a 'CredentialCache', which can't be done from here, so the documentation asks for one.
        for (var redirects = 0; redirects < MaxRedirects && GetRedirectUri(request.RequestUri, response) is { } redirectUri; redirects++)
        {
            var statusCode = response.StatusCode;
            response.Dispose();

            request.RequestUri = redirectUri;
            request.Headers.Authorization = null;
            request.Headers.ProxyAuthorization = null;

            if (RequiresGet(statusCode, request.Method))
            {
                request.Method = HttpMethod.Get;
                request.Content = null;

                if (request.Headers.TransferEncodingChunked == true)
                {
                    request.Headers.TransferEncodingChunked = false;
                }
            }

            EnsureAllowed(request, isRedirect: true);

            response = await base.SendAsync(request, cancellationToken);
        }

        return response;
    }

    private void EnsureAllowed(HttpRequestMessage request, bool isRedirect)
    {
        var uri = request.RequestUri;

        if (!_allowedHosts.IsAllowed(uri))
        {
            _logger.LogWarning("The HTTP Request task didn't send a request to '{Host}', as it isn't one of its allowed hosts. Redirect: {IsRedirect}.", GetHostAndPort(uri), isRedirect);

            throw new HttpRequestException($"The HTTP Request task can't send a request to '{GetHostAndPort(uri)}', as it isn't one of its allowed hosts.");
        }

        // The header can select another site of the server that receives the request.
        if (request.Headers.NonValidated.TryGetValues("Host", out var hostHeaders) &&
            (hostHeaders.Count != 1 || !_allowedHosts.IsAllowed(hostHeaders.ToString(), uri.Scheme)))
        {
            _logger.LogWarning("The HTTP Request task didn't send a request to '{Host}', as its 'Host' header '{HostHeader}' isn't one of its allowed hosts. Redirect: {IsRedirect}.", GetHostAndPort(uri), hostHeaders.ToString(), isRedirect);

            throw new HttpRequestException($"The HTTP Request task can't send a request with the 'Host' header '{hostHeaders}', as it isn't one of its allowed hosts.");
        }
    }

    private static string GetHostAndPort(Uri uri)
        => uri.GetComponents(UriComponents.HostAndPort, UriFormat.UriEscaped);

    private static Uri GetRedirectUri(Uri requestUri, HttpResponseMessage response)
    {
        if (response.StatusCode is not (
            HttpStatusCode.MultipleChoices or
            HttpStatusCode.Moved or
            HttpStatusCode.Found or
            HttpStatusCode.SeeOther or
            HttpStatusCode.TemporaryRedirect or
            HttpStatusCode.PermanentRedirect))
        {
            return null;
        }

        var location = response.Headers.Location;

        if (location is null)
        {
            return null;
        }

        if (!location.IsAbsoluteUri)
        {
            location = new Uri(requestUri, location);
        }

        // A redirect from HTTPS to HTTP isn't followed.
        return location.Scheme == Uri.UriSchemeHttps || (location.Scheme == Uri.UriSchemeHttp && requestUri.Scheme != Uri.UriSchemeHttps)
            ? location
            : null;
    }

    private static bool RequiresGet(HttpStatusCode statusCode, HttpMethod method)
    {
        return statusCode switch
        {
            HttpStatusCode.MultipleChoices or HttpStatusCode.Moved or HttpStatusCode.Found => method == HttpMethod.Post,
            HttpStatusCode.SeeOther => method != HttpMethod.Get && method != HttpMethod.Head,
            _ => false,
        };
    }
}
