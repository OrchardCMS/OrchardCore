using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrchardCore.Data.Documents;
using OrchardCore.Environment.Cache;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Events;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Modules;

namespace OrchardCore.Environment.Options;

/// <summary>
/// Defers distributed options invalidation until the current shell scope has committed successfully.
/// </summary>
public sealed class DefaultOptionsUpdateNotifier : IOptionsUpdateNotifier
{
    private readonly IDocumentStore _documentStore;
    private readonly HashSet<OptionsUpdateRequest> _pendingUpdates = [];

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

        _pendingUpdates.Add(new(typeof(TOptions), name ?? Microsoft.Extensions.Options.Options.DefaultName));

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
                        // Options that can't be rebuilt should not prevent the other ones from being updated.
                        scope.ServiceProvider.GetService<ILogger<DefaultOptionsUpdateNotifier>>()?.LogError(
                            ex, "Unable to update the options '{OptionsType}' named '{OptionsName}'.", update.OptionsType, update.Name);
                    }
                }

                // The other instances may not receive the signals, or while they still cache the previous documents,
                // so keep them in sync as if this tenant was released, but without releasing it locally.
                var releasing = scope.ServiceProvider.GetRequiredService<IShellHost>().ReleasingAsync;
                foreach (var handler in releasing?.GetInvocationList() ?? [])
                {
                    await ((ShellEvent)handler)(scope.ShellContext.Settings.Name);
                }
            }
            finally
            {
                _pendingUpdates.Clear();
                _commitRegistered = false;
                _commitSucceeded = false;
                _deferredTaskAdded = false;
            }
        });

        return this;
    }

    private readonly record struct OptionsUpdateRequest(Type OptionsType, string Name);
}
