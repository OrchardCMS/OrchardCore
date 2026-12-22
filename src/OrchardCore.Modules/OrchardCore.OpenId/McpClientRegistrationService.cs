using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using OrchardCore.Locking.Distributed;
using OrchardCore.OpenId.Abstractions.Descriptors;
using OrchardCore.OpenId.Abstractions.Managers;
using OrchardCore.OpenId.ViewModels;
using OrchardCore.RemoteManagement;
using ISession = YesSql.ISession;

namespace OrchardCore.OpenId;

/// <summary>Registers bounded, unprivileged MCP clients without changing server settings.</summary>
public sealed class McpClientRegistrationService
{
    internal const string ClientIdPrefix = "orchardcore-mcp-";

    // Long enough for a user to log in and consent. An address can register 10 clients per minute, so it can't
    // fill the registry with clients younger than this.
    private static readonly TimeSpan s_consentPeriod = TimeSpan.FromMinutes(10);

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IOpenIdApplicationManager _applicationManager;
    private readonly IOpenIdAuthorizationManager _authorizationManager;
    private readonly IDistributedLock _distributedLock;
    private readonly ISession _session;
    private readonly IOptions<RemoteManagementMcpOptions> _options;

    /// <summary>Initializes the McpClientRegistrationService service.</summary>
    public McpClientRegistrationService(IOpenIdApplicationManager applicationManager, IOpenIdAuthorizationManager authorizationManager, IDistributedLock distributedLock, ISession session, IOptions<RemoteManagementMcpOptions> options, IHttpContextAccessor httpContextAccessor)
    {
        _applicationManager = applicationManager;
        _authorizationManager = authorizationManager;
        _distributedLock = distributedLock;
        _session = session;
        _options = options;
        _httpContextAccessor = httpContextAccessor;
    }

    internal const string DynamicMarker = "orchardcore:remote-management:dynamic-mcp";
    private const string RegisteredAtProperty = "orchardcore:remote-management:registered-at";

    /// <summary>Creates a separate public application with explicit consent and PKCE.</summary>
    public async Task<OpenIdApplicationDescriptor> RegisterAsync(McpClientRegistrationRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        Validator.ValidateObject(request, new ValidationContext(request), validateAllProperties: true);
        if (!_options.Value.AllowDynamicClientRegistration)
        {
            throw new ValidationException("Automatic MCP client registration is disabled.");
        }

        if (request.TokenEndpointAuthMethod != "none" ||
            request.GrantTypes is not { Length: > 0 } ||
            !request.GrantTypes.Contains("authorization_code", StringComparer.Ordinal) ||
            request.GrantTypes.Any(grant => grant is not ("authorization_code" or "refresh_token")) ||
            request.ResponseTypes is not ["code"] ||
            request.ClientName?.Any(char.IsControl) == true)
        {
            throw new ValidationException("Only public authorization-code clients with optional refresh tokens are supported.");
        }

        var scopes = (request.Scope ?? RemoteManagementConstants.ManagementScope)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.Ordinal).ToArray();
        if (!scopes.Contains(RemoteManagementConstants.ManagementScope, StringComparer.Ordinal) ||
            scopes.Any(scope => scope is not ("openid" or "profile" or "roles" or "offline_access" or RemoteManagementConstants.ManagementScope)))
        {
            throw new ValidationException("Request orchardcore.management, optionally with openid, profile, roles, and offline_access.");
        }

        if (request.RedirectUris.Any(uri => string.IsNullOrWhiteSpace(uri) || uri.Length > 2048 || uri.Any(char.IsWhiteSpace)))
        {
            throw new McpRedirectUriException();
        }

        Uri[] redirects;
        try
        {
            redirects = RemoteManagementMcpConfigurationService.ParseRedirectUris(string.Join('\n', request.RedirectUris));
        }
        catch (ValidationException)
        {
            throw new McpRedirectUriException();
        }

        var descriptor = new OpenIdApplicationDescriptor
        {
            ClientId = ClientIdPrefix + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16)),
            DisplayName = string.IsNullOrWhiteSpace(request.ClientName) ? "MCP client (automatically registered)" : request.ClientName,
            ApplicationType = redirects.Any(uri => uri.IsLoopback) ? OpenIddictConstants.ApplicationTypes.Native : OpenIddictConstants.ApplicationTypes.Web,
            ClientType = OpenIddictConstants.ClientTypes.Public,
            ConsentType = OpenIddictConstants.ConsentTypes.Explicit,
        };
        var httpRequest = _httpContextAccessor.HttpContext.Request;
        var resource = new Uri($"{httpRequest.Scheme}://{httpRequest.Host}{httpRequest.PathBase}/mcp").AbsoluteUri;
        descriptor.Permissions.Add(OpenIddictConstants.Permissions.Prefixes.Resource + resource);
        descriptor.RedirectUris.UnionWith(redirects);
        descriptor.Requirements.Add(OpenIddictConstants.Requirements.Features.ProofKeyForCodeExchange);
        descriptor.Permissions.UnionWith([
            OpenIddictConstants.Permissions.Endpoints.Authorization,
            OpenIddictConstants.Permissions.Endpoints.Token,
            OpenIddictConstants.Permissions.Endpoints.Revocation,
            OpenIddictConstants.Permissions.ResponseTypes.Code,
        ]);
        descriptor.Permissions.UnionWith(request.GrantTypes.Select(grant => OpenIddictConstants.Permissions.Prefixes.GrantType + grant));
        descriptor.Permissions.UnionWith(scopes.Where(scope => scope != "offline_access").Select(scope => OpenIddictConstants.Permissions.Prefixes.Scope + scope));
        descriptor.Properties["orchardcore:remote-management:client"] = JsonSerializer.SerializeToElement("mcp");
        descriptor.Properties[DynamicMarker] = JsonSerializer.SerializeToElement(true);
        descriptor.Properties[RegisteredAtProperty] = JsonSerializer.SerializeToElement(DateTimeOffset.UtcNow.ToUnixTimeSeconds());

        // Serialize the count and commit across tenant nodes using the configured distributed lock.
        var (locker, locked) = await _distributedLock.TryAcquireLockAsync("MCP_CLIENT_REGISTRATION", TimeSpan.FromSeconds(3), TimeSpan.FromMinutes(1));
        if (!locked)
        {
            throw new McpRegistrationCapacityException();
        }

        await using (locker)
        {
            if (!await HasCapacityAsync(cancellationToken))
            {
                throw new McpRegistrationCapacityException();
            }

            await _applicationManager.CreateAsync(descriptor, cancellationToken);
            await _session.SaveChangesAsync(cancellationToken);
        }

        return descriptor;
    }

    // Registration is anonymous, so a full registry must not lock out clients: make room by removing
    // the oldest registrations that were never authorized by a user.
    private async Task<bool> HasCapacityAsync(CancellationToken cancellationToken)
    {
        var registered = 0;
        var removable = new List<(object Application, long RegisteredAt)>();
        var latest = DateTimeOffset.UtcNow.Subtract(s_consentPeriod).ToUnixTimeSeconds();
        await foreach (var application in _applicationManager.ListAsync(null, null, cancellationToken))
        {
            var properties = await _applicationManager.GetPropertiesAsync(application, cancellationToken);
            if (!properties.TryGetValue(DynamicMarker, out var marker) || marker.ValueKind != JsonValueKind.True)
            {
                continue;
            }

            registered++;
            var registeredAt = properties.TryGetValue(RegisteredAtProperty, out var value) ? value.GetInt64() : 0;
            if (registeredAt < latest)
            {
                removable.Add((application, registeredAt));
            }
        }

        var maximum = _options.Value.MaximumApplications;
        if (registered < maximum)
        {
            return true;
        }

        // Make room for several clients at once, so that the next registrations don't have to.
        var target = maximum - Math.Max(1, maximum / 10);
        foreach (var (application, _) in removable.OrderBy(entry => entry.RegisteredAt))
        {
            if (registered <= target)
            {
                break;
            }

            var id = await _applicationManager.GetIdAsync(application, cancellationToken);
            if (!await _authorizationManager.FindByApplicationIdAsync(id, cancellationToken).AnyAsync(cancellationToken))
            {
                await _applicationManager.DeleteAsync(application, cancellationToken);
                registered--;
            }
        }

        return registered < maximum;
    }
}

internal sealed class McpRedirectUriException : ValidationException
{
    public McpRedirectUriException() : base("Provide exact HTTPS or loopback HTTP callback URLs, without credentials, fragments, or wildcards.") { }
}

internal sealed class McpRegistrationCapacityException : Exception;

/// <summary>
/// Bounds anonymous registration attempts per remote address, so one caller can't lock out the others,
/// and with a higher ceiling per tenant and application instance, against callers using many addresses.
/// </summary>
public sealed class McpClientRegistrationLimiter : IDisposable
{
    private const int AddressPermitLimit = 10;
    private const int TenantPermitLimit = 100;

    private readonly PartitionedRateLimiter<string> _addressLimiter = PartitionedRateLimiter.Create<string, string>(address =>
        RateLimitPartition.GetFixedWindowLimiter(address, _ => CreateOptions(AddressPermitLimit)));

    private readonly PartitionedRateLimiter<string> _tenantLimiter = PartitionedRateLimiter.Create<string, string>(_ =>
        RateLimitPartition.GetFixedWindowLimiter(string.Empty, _ => CreateOptions(TenantPermitLimit)));

    private readonly PartitionedRateLimiter<string> _limiter;

    /// <summary>Initializes the McpClientRegistrationLimiter service.</summary>
    public McpClientRegistrationLimiter()
    {
        // The address comes first, so the attempts it rejects don't consume the budget of the tenant.
        _limiter = PartitionedRateLimiter.CreateChained(_addressLimiter, _tenantLimiter);
    }

    /// <summary>Attempts to acquire a registration permit without queuing.</summary>
    /// <param name="remoteAddress">The remote address of the caller, when known.</param>
    public RateLimitLease AttemptAcquire(string remoteAddress) => _limiter.AttemptAcquire(remoteAddress ?? "unknown");

    /// <inheritdoc />
    public void Dispose()
    {
        // A chained limiter doesn't dispose the limiters it chains.
        _limiter.Dispose();
        _addressLimiter.Dispose();
        _tenantLimiter.Dispose();
    }

    private static FixedWindowRateLimiterOptions CreateOptions(int permitLimit) => new()
    {
        PermitLimit = permitLimit,
        Window = TimeSpan.FromMinutes(1),
        QueueLimit = 0,
    };
}
