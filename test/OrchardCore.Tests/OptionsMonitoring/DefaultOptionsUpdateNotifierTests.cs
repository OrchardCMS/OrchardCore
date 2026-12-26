using OrchardCore.Data.Documents;
using OrchardCore.Environment.Cache;
using OrchardCore.Environment.Options;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Builders;
using OrchardCore.Environment.Shell.Scope;

namespace OrchardCore.Tests.OptionsMonitoring;

public class DefaultOptionsUpdateNotifierTests
{
    [Fact]
    public async Task RequestUpdate_CommitSucceeded_NotifiesOtherInstancesOnceWithoutReleasingTenant()
    {
        var harness = new NotifierHarness();

        await harness.RunAsync();

        Assert.Equal([NotifierHarness.FirstKey, NotifierHarness.SecondKey], harness.SignaledKeys.Order());
        Assert.Equal([ShellSettings.DefaultShellName], harness.ReleasingTenants);

        harness.ShellHost.Verify(host => host.ReleaseShellContextAsync(It.IsAny<ShellSettings>(), It.IsAny<bool>()), Times.Never);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RequestUpdate_OptionsThatCannotBeRebuilt_StillUpdatesOthersAndNotifiesOtherInstances(bool firstFails)
    {
        var harness = new NotifierHarness
        {
            FailingKey = firstFails ? NotifierHarness.FirstKey : NotifierHarness.SecondKey,
        };

        await harness.RunAsync();

        Assert.Equal([NotifierHarness.FirstKey, NotifierHarness.SecondKey], harness.SignaledKeys.Order());
        Assert.Equal([ShellSettings.DefaultShellName], harness.ReleasingTenants);
    }

    [Fact]
    public async Task RequestUpdate_CommitNotSucceeded_DoesNotSignalNorNotifyOtherInstances()
    {
        var harness = new NotifierHarness { CommitSucceeds = false };

        await harness.RunAsync();

        Assert.Empty(harness.SignaledKeys);
        Assert.Empty(harness.ReleasingTenants);
    }

    private sealed class NotifierHarness
    {
        public static readonly string FirstKey = OptionsUpdateSignal.GetKey(typeof(FirstOptions), string.Empty);

        public static readonly string SecondKey = OptionsUpdateSignal.GetKey(typeof(SecondOptions), string.Empty);

        public bool CommitSucceeds { get; set; } = true;

        public string FailingKey { get; set; }

        public List<string> SignaledKeys { get; } = [];

        public List<string> ReleasingTenants { get; } = [];

        public Mock<IShellHost> ShellHost { get; } = new();

        public async Task RunAsync()
        {
            var afterCommitCallbacks = new List<DocumentStoreCommitSuccessDelegate>();

            var documentStore = new Mock<IDocumentStore>();
            documentStore
                .Setup(store => store.AfterCommitSuccess<DefaultOptionsUpdateNotifier>(It.IsAny<DocumentStoreCommitSuccessDelegate>()))
                .Callback<DocumentStoreCommitSuccessDelegate>(afterCommitCallbacks.Add);

            var signal = new Mock<ISignal>();
            signal
                .Setup(signal => signal.SignalTokenAsync(It.IsAny<string>()))
                .Callback<string>(SignaledKeys.Add)
                .Returns<string>(key => key == FailingKey
                    ? Task.FromException(new AggregateException())
                    : Task.CompletedTask);

            ShellHost
                .Setup(host => host.GetScopeAsync(It.IsAny<ShellSettings>()))
                .ThrowsAsync(new InvalidOperationException());

            ShellHost
                .SetupGet(host => host.ReleasingAsync)
                .Returns(tenant =>
                {
                    ReleasingTenants.Add(tenant);
                    return Task.CompletedTask;
                });

            var services = new ServiceCollection()
                .AddLogging()
                .AddSingleton(documentStore.Object)
                .AddSingleton(signal.Object)
                .AddSingleton(ShellHost.Object)
                .AddScoped<IOptionsUpdateNotifier, DefaultOptionsUpdateNotifier>();

            var shellContext = new ShellContext
            {
                Settings = new ShellSettings().AsDefaultShell().AsRunning(),
                ServiceProvider = services.BuildServiceProvider(),
            };

            // The deferred tasks queued by the notifier run when this scope ends.
            await new ShellScope(shellContext).UsingAsync(async scope =>
            {
                scope.ServiceProvider.GetRequiredService<IOptionsUpdateNotifier>()
                    .RequestUpdate<FirstOptions>()
                    .RequestUpdate<SecondOptions>()
                    .RequestUpdate<FirstOptions>();

                if (CommitSucceeds)
                {
                    foreach (var callback in afterCommitCallbacks.ToArray())
                    {
                        await callback();
                    }
                }
            }, activateShell: false);
        }
    }

    private sealed class FirstOptions;

    private sealed class SecondOptions;
}
