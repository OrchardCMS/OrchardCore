using Microsoft.Extensions.Primitives;
using OrchardCore.Environment.Cache;

namespace OrchardCore.Secrets.Services;

/// <summary>
/// Notifies the changes of the secrets through a signal, so all the instances of the tenant are notified.
/// </summary>
public sealed class SecretChangeTokenProvider : ISecretChangeTokenProvider
{
    internal const string SignalKey = "OrchardCore.Secrets.Changed";

    private readonly ISignal _signal;

    public SecretChangeTokenProvider(ISignal signal)
    {
        _signal = signal;
    }

    /// <inheritdoc />
    public IChangeToken GetChangeToken()
        => _signal.GetToken(SignalKey);

    /// <inheritdoc />
    public Task NotifyChangedAsync()
        => _signal.SignalTokenAsync(SignalKey);
}
