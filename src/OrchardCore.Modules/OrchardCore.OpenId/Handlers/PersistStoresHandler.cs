using Microsoft.Extensions.DependencyInjection;
using OpenIddict.Server;
using YesSql;
using static OpenIddict.Server.AspNetCore.OpenIddictServerAspNetCoreHandlers;
using static OpenIddict.Server.OpenIddictServerEvents;
using static OpenIddict.Server.OpenIddictServerHandlers.Authentication;

namespace OrchardCore.OpenId.Handlers;

/// <summary>
/// Ensures that changes to any of the OpenId Stores are committed to the database before the response is
/// transmitted to the client, e.g. before generated tokens are returned, or before a revocation is confirmed.
/// </summary>
public sealed class PersistStoresHandler :
    IOpenIddictServerHandler<ProcessSignInContext>,
    IOpenIddictServerHandler<ApplyRevocationResponseContext>
{
    private readonly ISession _session;

    public PersistStoresHandler(ISession session)
    {
        _session = session;
    }

    /// <summary>
    /// Gets the descriptor that commits the changes made to the stores while signing in, before the tokens are
    /// returned to the client.
    /// </summary>
    public static OpenIddictServerHandlerDescriptor Descriptor { get; }
        = OpenIddictServerHandlerDescriptor.CreateBuilder<ProcessSignInContext>()
            .UseScopedHandler(static provider => new PersistStoresHandler(provider.GetRequiredService<ISession>()))
            .SetOrder(ApplyAuthorizationResponse<ProcessSignInContext>.Descriptor.Order - 1_000)
            .SetType(OpenIddictServerHandlerType.Custom)
            .Build();

    /// <summary>
    /// Gets the descriptor that commits the revocation of a token, before the revocation response is returned to
    /// the client, so that a successful response is never returned for a revocation that was not persisted.
    /// </summary>
    public static OpenIddictServerHandlerDescriptor RevocationDescriptor { get; }
        = OpenIddictServerHandlerDescriptor.CreateBuilder<ApplyRevocationResponseContext>()
            .UseScopedHandler(static provider => new PersistStoresHandler(provider.GetRequiredService<ISession>()))
            .SetOrder(AttachHttpResponseCode<ApplyRevocationResponseContext>.Descriptor.Order - 1_000)
            .SetType(OpenIddictServerHandlerType.Custom)
            .Build();

    /// <inheritdoc/>
    public async ValueTask HandleAsync(ProcessSignInContext context)
    {
        if (context.IsRejected)
        {
            return;
        }

        // Persist changes made to the OpenId stores by forcing a database commit on the YesSql session.
        await _session.SaveChangesAsync();
    }

    /// <inheritdoc/>
    public async ValueTask HandleAsync(ApplyRevocationResponseContext context)
    {
        // Persist the revocation by forcing a database commit on the YesSql session. If the commit fails, the
        // exception prevents a successful response from being returned for a token that is still valid.
        await _session.SaveChangesAsync();
    }
}
