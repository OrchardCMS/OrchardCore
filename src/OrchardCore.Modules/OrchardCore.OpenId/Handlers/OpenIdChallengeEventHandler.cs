using OpenIddict.Client;
using OrchardCore.OpenId.Settings;
using static OpenIddict.Client.OpenIddictClientEvents;

namespace OrchardCore.OpenId.Handlers;

internal sealed class OpenIdChallengeEventHandler : IOpenIddictClientHandler<ProcessChallengeContext>
{
    public static OpenIddictClientHandlerDescriptor Descriptor { get; }
        = OpenIddictClientHandlerDescriptor.CreateBuilder<ProcessChallengeContext>()
            .UseSingletonHandler<OpenIdChallengeEventHandler>()
            .SetOrder(OpenIddictClientHandlers.AttachCustomChallengeParameters.Descriptor.Order - 1)
            .SetType(OpenIddictClientHandlerType.BuiltIn)
            .Build();

    public ValueTask HandleAsync(ProcessChallengeContext context)
    {
        // The settings are only attached to the client registration managed by Orchard.
        if (!context.Registration.Properties.TryGetValue(OpenIdConstants.Client.SettingsProperty, out var value) ||
            value is not OpenIdClientSettings settings)
        {
            return default;
        }

        // OpenIddict sends a regular authorization request when the server doesn't expose a
        // PAR endpoint, so the challenge must be rejected here when the settings require one.
        if (settings.PushedAuthorizationBehavior is OpenIdPushedAuthorizationBehavior.Require &&
            context.Configuration.PushedAuthorizationEndpoint is null)
        {
            throw new InvalidOperationException("Pushed authorization is required by the OpenID client settings, but the identity provider doesn't advertise a pushed authorization endpoint.");
        }

        // Attach the custom parameters set by the user.
        if (settings.Parameters is { Length: > 0 } parameters)
        {
            foreach (var parameter in parameters)
            {
                context.Parameters[parameter.Name] = parameter.Value;
            }
        }

        return default;
    }
}
