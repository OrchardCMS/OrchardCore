using System.Buffers;
using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.Workflows.Http.Models;

namespace OrchardCore.Workflows.Http.Services;

/// <summary>
/// Matches the hosts of requests with <see cref="HttpRequestTaskOptions.AllowedHosts"/>.
/// </summary>
internal sealed class HttpRequestTaskAllowedHosts
{
    private const string SubdomainsPrefix = "*.";

    // Only a host and a port are expected, so that no other part of a URL is silently ignored.
    private static readonly SearchValues<char> s_invalidAuthorityChars = SearchValues.Create("/\\?#@% \t");

    private readonly List<AllowedHost> _allowedHosts = [];

    public HttpRequestTaskAllowedHosts(IOptions<HttpRequestTaskOptions> options, ILogger<HttpRequestTaskAllowedHosts> logger)
    {
        foreach (var entry in options.Value.AllowedHosts ?? [])
        {
            if (TryParseEntry(entry, out var allowedHost))
            {
                _allowedHosts.Add(allowedHost);
            }
            else
            {
                logger.LogWarning("The entry '{AllowedHost}' of the allowed hosts of the HTTP Request task isn't a valid host, and is ignored.", entry);
            }
        }
    }

    /// <summary>
    /// Whether requests can be sent to the host and port of the given absolute URI.
    /// </summary>
    public bool IsAllowed(Uri uri)
    {
        var host = NormalizeHost(uri);

        if (string.IsNullOrEmpty(host))
        {
            return false;
        }

        foreach (var allowedHost in _allowedHosts)
        {
            if (allowedHost.Port is not null && allowedHost.Port != uri.Port)
            {
                continue;
            }

            if (allowedHost.IsSubdomains
                ? !IsIPAddress(uri) && host.EndsWith(allowedHost.Host, StringComparison.OrdinalIgnoreCase) && host.Length > allowedHost.Host.Length
                : string.Equals(host, allowedHost.Host, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Whether the given value of a <c>Host</c> header names an allowed host. A value without a port has the default port of
    /// the scheme.
    /// </summary>
    public bool IsAllowed(string hostHeader, string scheme)
        => TryParseAuthority(hostHeader, scheme, out var uri) && IsAllowed(uri);

    private static bool TryParseEntry(string entry, out AllowedHost allowedHost)
    {
        allowedHost = default;

        var authority = entry?.Trim();
        var isSubdomains = authority?.StartsWith(SubdomainsPrefix, StringComparison.Ordinal) == true;

        if (isSubdomains)
        {
            authority = authority[SubdomainsPrefix.Length..];
        }

        if (!TryParseAuthority(authority, Uri.UriSchemeHttp, out var httpUri) ||
            !TryParseAuthority(authority, Uri.UriSchemeHttps, out var httpsUri))
        {
            return false;
        }

        var host = NormalizeHost(httpUri);

        if (string.IsNullOrEmpty(host) || host.Contains('*') || (isSubdomains && IsIPAddress(httpUri)))
        {
            return false;
        }

        // Without a port, each scheme has its own default one.
        int? port = httpUri.Port == httpsUri.Port ? httpUri.Port : null;

        allowedHost = new AllowedHost(isSubdomains ? "." + host : host, port, isSubdomains);

        return true;
    }

    private static bool TryParseAuthority(string value, string scheme, out Uri uri)
    {
        uri = null;
        value = value?.Trim();

        return !string.IsNullOrEmpty(value) &&
            !value.AsSpan().ContainsAny(s_invalidAuthorityChars) &&
            Uri.TryCreate($"{scheme}://{value}", UriKind.Absolute, out uri);
    }

    /// <summary>
    /// Gets a single form for the hosts that are the same: the Punycode form of an internationalized name, without the
    /// trailing dot of a fully qualified name, and the shortest form of an IP address, as IPv4 when it's mapped to IPv6.
    /// </summary>
    private static string NormalizeHost(Uri uri)
    {
        var host = uri.IdnHost;

        if (IsIPAddress(uri) && IPAddress.TryParse(host, out var address))
        {
            return (address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address).ToString();
        }

        return host.EndsWith('.') ? host[..^1] : host;
    }

    private static bool IsIPAddress(Uri uri)
        => uri.HostNameType is UriHostNameType.IPv4 or UriHostNameType.IPv6;

    private readonly record struct AllowedHost(string Host, int? Port, bool IsSubdomains);
}
