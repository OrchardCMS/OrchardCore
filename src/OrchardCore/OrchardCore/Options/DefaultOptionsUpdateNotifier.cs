using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrchardCore.Data.Documents;
using OrchardCore.Environment.Cache;
using OrchardCore.Environment.Shell.Distributed;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Modules;

namespace OrchardCore.Environment.Options;

/// <summary>
/// Defers distributed options invalidation until the current shell scope has committed successfully.
/// </summary>
/// <remarks>
/// The options are invalidated in the order they were first requested, so an options type that
/// is built from another one should be requested after it.
/// </remarks>
public sealed class DefaultOptionsUpdateNotifier : IOptionsUpdateNotifier
{
    private readonly IDocumentStore _documentStore;
    private readonly List<OptionsUpdateRequest> _pendingUpdates = [];
    private readonly HashSet<OptionsUpdateRequest> _requestedUpdates = [];

    private bool _commitRegistered;
    private bool _commitSucceeded;
    private bool _deferredTaskAdded;

    public DefaultOptionsUpdateNotifier(IDocumentStore documentStore)
    {
        _documentStore = documentStore;
    }

    public IOptionsUpdateNotifier RequestUpdate<TOptions>(string name = "") where TOptions : class
    {
        if (ShellScope.Current is null)
        {
            throw new InvalidOperationException($"'{nameof(IOptionsUpdateNotifier)}' can only be used from an active shell scope.");
        }

        var request = new OptionsUpdateRequest(typeof(TOptions), name ?? Microsoft.Extensions.Options.Options.DefaultName);

        if (_requestedUpdates.Add(request))
        {
            _pendingUpdates.Add(request);
        }

        if (!_commitRegistered)
        {
            _commitRegistered = true;

            _documentStore.AfterCommitSuccess<DefaultOptionsUpdateNotifier>(() =>
            {
                _commitSucceeded = true;
                return Task.CompletedTask;
            });
        }

        if (_deferredTaskAdded)
        {
            return this;
        }

        _deferredTaskAdded = true;

        ShellScope.AddDeferredTask(async scope =>
        {
            try
            {
                if (!_commitSucceeded || _pendingUpdates.Count == 0)
                {
                    return;
                }

                var signal = scope.ServiceProvider.GetRequiredService<ISignal>();

                foreach (var update in _pendingUpdates)
                {
                    try
                    {
                        await signal.SignalTokenAsync(OptionsUpdateSignal.GetKey(update.OptionsType, update.Name));
                    }
                    catch (Exception ex) when (!ex.IsFatal())
                    {
                        // Options that can't be rebuilt should not prevent the other ones from being updated,
                        // nor the other instances from being notified.
                        scope.ServiceProvider.GetService<ILogger<DefaultOptionsUpdateNotifier>>()?.LogError(
                            ex, "Unable to update the options '{OptionsType}' named '{OptionsName}'.", update.OptionsType, update.Name);
                    }
                }

                // Let the other instances of this tenant know that its options have been updated.
                var shellOptionsEvents = scope.ServiceProvider.GetService<ShellOptionsEvents>();
                if (shellOptionsEvents is not null)
                {
                    await shellOptionsEvents.InvokeUpdatedAsync(scope.ShellContext.Settings.Name);
                }
            }
            finally
            {
                _pendingUpdates.Clear();
                _requestedUpdates.Clear();
                _commitRegistered = false;
                _commitSucceeded = false;
                _deferredTaskAdded = false;
            }
        });

        return this;
    }

    private readonly record struct OptionsUpdateRequest(Type OptionsType, string Name);
}
