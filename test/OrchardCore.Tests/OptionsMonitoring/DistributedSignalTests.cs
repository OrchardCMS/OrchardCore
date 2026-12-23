using OrchardCore.Caching.Distributed;
using OrchardCore.Environment.Cache;
using OrchardCore.Environment.Options;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Builders;
using OrchardCore.Environment.Shell.Scope;

namespace OrchardCore.Tests.OptionsMonitoring;

public class DistributedSignalTests
{
    [Fact]
    public async Task MessageReceived_OutsideOfShellScope_RebuildsOptionsInShellScope()
    {
        var messageBus = new TestMessageBus();
        ShellContext rebuiltIn = null;

        var services = new ServiceCollection()
            .AddLogging()
            .AddSingleton<ISignal>(new DistributedSignal(messageBus))
            .AddOptions()
            .Configure<TestOptions>(_ => rebuiltIn = ShellScope.Context)
            .AddSignalOptionsChangeTokenSource<TestOptions>();

        var shellContext = new ShellContext
        {
            Settings = new ShellSettings().AsDefaultShell().AsRunning(),
            ServiceProvider = services.BuildServiceProvider(),
        };

        // The signal subscribes to the message bus while the tenant is activated.
        await new ShellScope(shellContext).UsingAsync(async scope =>
        {
            await scope.ServiceProvider.GetRequiredService<ISignal>().ActivatedAsync();
            _ = scope.ServiceProvider.GetRequiredService<IOptionsMonitor<TestOptions>>().CurrentValue;
        }, activateShell: false);

        rebuiltIn = null;
        Assert.Null(ShellScope.Current);

        messageBus.Receive(OptionsUpdateSignal.GetKey(typeof(TestOptions), string.Empty));

        Assert.Same(shellContext, rebuiltIn);
        Assert.Null(ShellScope.Current);
    }

    [Fact]
    public async Task SignalTokenAsync_LocalCallbackThatFails_StillPublishesMessage()
    {
        var messageBus = new TestMessageBus();
        ISignal signal = new DistributedSignal(messageBus);

        using var registration = signal.GetToken("Key").RegisterChangeCallback(_ => throw new InvalidOperationException(), null);

        await Assert.ThrowsAsync<AggregateException>(() => signal.SignalTokenAsync("Key"));

        Assert.Equal(["Key"], messageBus.PublishedMessages);
    }

    [Fact]
    public async Task SignalTokenAsync_ThroughBaseClass_OnlySignalsLocally()
    {
        var messageBus = new TestMessageBus();
        Signal signal = new DistributedSignal(messageBus);

        var token = signal.GetToken("Key");
        await signal.SignalTokenAsync("Key");

        // An instance refreshing its options after an update of another one should not signal it back.
        Assert.True(token.HasChanged);
        Assert.Empty(messageBus.PublishedMessages);
    }

    private sealed class TestMessageBus : IMessageBus
    {
        private Action<string, string> _handler;

        public List<string> PublishedMessages { get; } = [];

        public Task SubscribeAsync(string channel, Action<string, string> handler)
        {
            _handler = handler;
            return Task.CompletedTask;
        }

        public Task PublishAsync(string channel, string message)
        {
            PublishedMessages.Add(message);
            return Task.CompletedTask;
        }

        public void Receive(string message) => _handler("Signal", message);
    }

    private sealed class TestOptions;
}
