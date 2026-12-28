using Microsoft.Extensions.Primitives;
using OrchardCore.Environment.Cache;
using OrchardCore.Environment.Shell.Builders;
using OrchardCore.Environment.Shell.Scope;

namespace OrchardCore.Caching.Distributed;

/// <summary>
/// Distributed implementation of <see cref="Signal"/> using an <see cref="IMessageBus"/>.
/// </summary>
public class DistributedSignal : Signal, ISignal
{
    private readonly IMessageBus _messageBus;

    public DistributedSignal(IMessageBus messageBus) => _messageBus = messageBus;

    IChangeToken ISignal.GetToken(string key) => GetToken(key);

    async Task ISignal.SignalTokenAsync(string key)
    {
        try
        {
            SignalToken(key);
        }
        finally
        {
            // Still signal the other instances if a local callback has failed.
            await _messageBus.PublishAsync("Signal", key);
        }
    }

    public override Task ActivatedAsync()
    {
        var shellContext = ShellScope.Context;

        return _messageBus.SubscribeAsync("Signal", (channel, message) => ReceiveAsync(shellContext, message).GetAwaiter().GetResult());
    }

    /// <summary>
    /// Triggers a token signaled by another instance.
    /// </summary>
    /// <remarks>
    /// The message bus invokes its handlers outside of any shell scope, but the callbacks of the token may need one,
    /// e.g. to rebuild options from the site settings.
    /// </remarks>
    private async Task ReceiveAsync(ShellContext shellContext, string key)
    {
        var scope = shellContext is not null ? await shellContext.CreateScopeAsync() : null;
        if (scope is null)
        {
            SignalToken(key);
            return;
        }

        await scope.UsingServiceScopeAsync(_ =>
        {
            SignalToken(key);
            return Task.CompletedTask;
        });
    }
}
