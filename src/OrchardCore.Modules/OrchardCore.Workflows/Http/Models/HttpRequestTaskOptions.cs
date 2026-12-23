namespace OrchardCore.Workflows.Http.Models;

/// <summary>
/// The options of the HTTP Request task (<c>OrchardCore:OrchardCore_Workflows:HttpRequestTask</c>).
/// </summary>
public sealed class HttpRequestTaskOptions
{
    /// <summary>
    /// The hosts that the task can send requests to, including by following a redirect or by setting a <c>Host</c> header.
    /// The hosts aren't restricted when it's <see langword="null"/> or empty, which is the default.
    /// </summary>
    /// <remarks>
    /// An entry is a host name or an IP address, such as <c>api.example.com</c>, <c>10.0.0.5</c> or <c>[::1]</c>, optionally
    /// followed by a port, without which every port is allowed. <c>*.example.com</c> allows the subdomains of
    /// <c>example.com</c>, but not <c>example.com</c> itself. An entry that isn't valid allows no host.
    /// </remarks>
    public string[] AllowedHosts { get; set; } = [];
}
