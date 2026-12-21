using Microsoft.Extensions.Options;
using OrchardCore.Environment.Cache;
using OrchardCore.Environment.Options;
using OrchardCore.Modules;

namespace OrchardCore.Tests.OptionsMonitoring;

public class SignalOptionsChangeTokenSourceTests
{
    [Fact]
    public async Task SignalTokenAsync_DefaultName_RefreshesDefaultOptions()
    {
        using var provider = CreateServiceProvider(services => services.AddSignalOptionsChangeTokenSource<TestOptions>());

        var monitor = provider.GetRequiredService<IOptionsMonitor<TestOptions>>();
        var signal = provider.GetRequiredService<ISignal>();

        var version = monitor.CurrentValue.Version;

        await signal.SignalTokenAsync(OptionsUpdateSignal.GetKey(typeof(TestOptions), string.Empty));

        Assert.NotEqual(version, monitor.CurrentValue.Version);
    }

    [Fact]
    public async Task SignalTokenAsync_NamedSource_RefreshesOnlyThatName()
    {
        using var provider = CreateServiceProvider(services => services
            .AddSignalOptionsChangeTokenSource<TestOptions>("First")
            .AddSignalOptionsChangeTokenSource<TestOptions>("Second"));

        var monitor = provider.GetRequiredService<IOptionsMonitor<TestOptions>>();
        var signal = provider.GetRequiredService<ISignal>();

        var first = monitor.Get("First").Version;
        var second = monitor.Get("Second").Version;

        await signal.SignalTokenAsync(OptionsUpdateSignal.GetKey(typeof(TestOptions), "First"));

        Assert.NotEqual(first, monitor.Get("First").Version);
        Assert.Equal(second, monitor.Get("Second").Version);

        second = monitor.Get("Second").Version;

        await signal.SignalTokenAsync(OptionsUpdateSignal.GetKey(typeof(TestOptions), "Second"));

        Assert.NotEqual(second, monitor.Get("Second").Version);
    }

    [Fact]
    public void AddSignalOptionsChangeTokenSource_SameNameTwice_RegistersOneSource()
    {
        using var provider = CreateServiceProvider(services => services
            .AddSignalOptionsChangeTokenSource<TestOptions>()
            .AddSignalOptionsChangeTokenSource<TestOptions>()
            .AddSignalOptionsChangeTokenSource<TestOptions>("First")
            .AddSignalOptionsChangeTokenSource<TestOptions>("First")
            .AddSignalOptionsChangeTokenSource<TestOptions>(string.Empty));

        var sources = provider.GetServices<IOptionsChangeTokenSource<TestOptions>>()
            .Select(source => source.Name)
            .Order()
            .ToArray();

        Assert.Equal([string.Empty, "First"], sources);
    }

    [Fact]
    public async Task SignalTokenAsync_AllKey_RefreshesEveryObservedOptions()
    {
        using var provider = CreateServiceProvider(services => services
            .AddSignalOptionsChangeTokenSource<TestOptions>()
            .AddSignalOptionsChangeTokenSource<TestOptions>("First")
            .AddSignalOptionsChangeTokenSource<OtherOptions>());

        var monitor = provider.GetRequiredService<IOptionsMonitor<TestOptions>>();
        var otherMonitor = provider.GetRequiredService<IOptionsMonitor<OtherOptions>>();
        var signal = provider.GetRequiredService<ISignal>();

        for (var i = 0; i < 2; i++)
        {
            var defaultVersion = monitor.CurrentValue.Version;
            var namedVersion = monitor.Get("First").Version;
            var otherVersion = otherMonitor.CurrentValue.Version;

            await signal.SignalTokenAsync(OptionsUpdateSignal.AllKey);

            Assert.NotEqual(defaultVersion, monitor.CurrentValue.Version);
            Assert.NotEqual(namedVersion, monitor.Get("First").Version);
            Assert.NotEqual(otherVersion, otherMonitor.CurrentValue.Version);
        }
    }

    [Fact]
    public async Task SignalAllAsync_OptionsBuiltFromOtherOptions_RebuildsFromUpdatedOptions()
    {
        var store = new SourceStore { Value = 1 };

        var services = new ServiceCollection()
            .AddSingleton<ISignal, Signal>()
            .AddSingleton(store)
            .AddOptions()
            .AddSignalOptionsChangeTokenSource<SourceOptions>()
            .AddSignalOptionsChangeTokenSource<DerivedOptions>()
            .AddSignalOptionsChangeTokenSource<TopOptions>();

        services.AddTransient<IConfigureOptions<SourceOptions>, ConfigureSourceOptions>();
        services.AddTransient<IConfigureOptions<DerivedOptions>, ConfigureDerivedOptions>();
        services.AddTransient<IConfigureOptions<TopOptions>, ConfigureTopOptions>();

        using var provider = services.BuildServiceProvider();

        var monitor = provider.GetRequiredService<IOptionsMonitor<TopOptions>>();
        Assert.Equal(1, monitor.CurrentValue.Value);

        store.Value = 2;

        await OptionsUpdateSignal.SignalAllAsync(provider.GetRequiredService<ISignal>());

        Assert.Equal(2, monitor.CurrentValue.Value);
    }

    [Fact]
    public void AddSignalOptionsChangeTokenSource_NoSignalService_BuildsOptions()
    {
        // An application that doesn't register the caching services, e.g. a plain MVC application, has no signal.
        using var provider = new ServiceCollection()
            .AddOptions()
            .Configure<TestOptions>(options => options.Version = 1)
            .AddSignalOptionsChangeTokenSource<TestOptions>()
            .AddSignalOptionsChangeTokenSource<TestOptions>("First")
            .BuildServiceProvider();

        var monitor = provider.GetRequiredService<IOptionsMonitor<TestOptions>>();

        Assert.Equal(1, monitor.CurrentValue.Version);
        Assert.Equal(0, monitor.Get("First").Version);
    }

    [Fact]
    public async Task SignalTokenAsync_OtherOptionsKey_DoesNotRefresh()
    {
        using var provider = CreateServiceProvider(services => services
            .AddSignalOptionsChangeTokenSource<TestOptions>()
            .AddSignalOptionsChangeTokenSource<OtherOptions>());

        var monitor = provider.GetRequiredService<IOptionsMonitor<TestOptions>>();
        var signal = provider.GetRequiredService<ISignal>();

        var version = monitor.CurrentValue.Version;

        await signal.SignalTokenAsync(OptionsUpdateSignal.GetKey(typeof(OtherOptions), string.Empty));

        Assert.Equal(version, monitor.CurrentValue.Version);
    }

    [Fact]
    public async Task SignalTokenAsync_FromAnotherAsyncFlow_RebuildsOptionsInTheSignalingFlow()
    {
        var asyncFlow = new AsyncLocal<string>();
        string rebuiltInFlow = null;

        using var provider = CreateServiceProvider(services => services
            .AddSignalOptionsChangeTokenSource<TestOptions>()
            .Configure<TestOptions>(_ => rebuiltInFlow = asyncFlow.Value));

        var signal = provider.GetRequiredService<ISignal>();

        // The options monitor registers its change callbacks when it is first resolved, e.g. in a shell scope
        // that is cleared afterwards, but the options are eagerly rebuilt in the flow that sends the signal,
        // e.g. a deferred task with its own shell scope, so that they can use the services of this flow.
        await Task.Run(() =>
        {
            asyncFlow.Value = "Building";
            _ = provider.GetRequiredService<IOptionsMonitor<TestOptions>>().CurrentValue;
        }, TestContext.Current.CancellationToken);

        await Task.Run(async () =>
        {
            asyncFlow.Value = "Signaling";
            await signal.SignalTokenAsync(OptionsUpdateSignal.GetKey(typeof(TestOptions), string.Empty));
        }, TestContext.Current.CancellationToken);

        Assert.Equal("Signaling", rebuiltInFlow);
    }

    [Fact]
    public async Task SignalAllAsync_OptionsThatCannotBeRebuilt_RebuildsOtherOptionsFromUpdatedOptions()
    {
        var store = new SourceStore { Value = 1 };
        var failing = false;

        var services = new ServiceCollection()
            .AddSingleton<ISignal, Signal>()
            .AddSingleton(store)
            .AddOptions()
            .Configure<TestOptions>(_ =>
            {
                if (failing)
                {
                    throw new InvalidOperationException();
                }
            })
            .AddSignalOptionsChangeTokenSource<TestOptions>()
            .AddSignalOptionsChangeTokenSource<SourceOptions>()
            .AddSignalOptionsChangeTokenSource<DerivedOptions>()
            .AddSignalOptionsChangeTokenSource<TopOptions>();

        services.AddTransient<IConfigureOptions<SourceOptions>, ConfigureSourceOptions>();
        services.AddTransient<IConfigureOptions<DerivedOptions>, ConfigureDerivedOptions>();
        services.AddTransient<IConfigureOptions<TopOptions>, ConfigureTopOptions>();

        using var provider = services.BuildServiceProvider();

        // The callbacks of a signal are invoked from the last one registered to the first one,
        // so resolve the source options first for the derived ones to be rebuilt before them.
        _ = provider.GetRequiredService<IOptionsMonitor<SourceOptions>>().CurrentValue;
        _ = provider.GetRequiredService<IOptionsMonitor<TestOptions>>().CurrentValue;

        var monitor = provider.GetRequiredService<IOptionsMonitor<TopOptions>>();
        Assert.Equal(1, monitor.CurrentValue.Value);

        store.Value = 2;
        failing = true;

        await Assert.ThrowsAsync<AggregateException>(() => OptionsUpdateSignal.SignalAllAsync(provider.GetRequiredService<ISignal>()));

        Assert.Equal(2, monitor.CurrentValue.Value);
    }

    [Fact]
    public async Task SignalTokenAsync_SeveralTimes_KeepsOneRegistrationPerToken()
    {
        var signal = new RegistrationCountingSignal();

        using var registration = ChangeToken.OnChange(
            new SignalOptionsChangeTokenSource<TestOptions>(signal).GetChangeToken,
            () => { });

        for (var i = 0; i < 5; i++)
        {
            await signal.SignalTokenAsync(OptionsUpdateSignal.GetKey(typeof(TestOptions), string.Empty));
        }

        // One on the token of the options, and one on the token of all the options that has never been signaled.
        Assert.Equal(2, signal.ActiveRegistrations);
    }

    private static ServiceProvider CreateServiceProvider(Action<IServiceCollection> configure)
    {
        var services = new ServiceCollection();
        var version = 0;

        services.AddSingleton<ISignal, Signal>();
        services.AddOptions();
        services.ConfigureAll<TestOptions>(options => options.Version = Interlocked.Increment(ref version));
        services.ConfigureAll<OtherOptions>(options => options.Version = Interlocked.Increment(ref version));

        configure(services);

        return services.BuildServiceProvider();
    }

    private sealed class TestOptions
    {
        public int Version { get; set; }
    }

    private sealed class OtherOptions
    {
        public int Version { get; set; }
    }

    private sealed class RegistrationCountingSignal : ModularTenantEvents, ISignal
    {
        private readonly Signal _signal = new();

        public int ActiveRegistrations { get; private set; }

        public IChangeToken GetToken(string key) => new CountingChangeToken(this, _signal.GetToken(key));

        public Task SignalTokenAsync(string key) => _signal.SignalTokenAsync(key);

        private sealed class CountingChangeToken : IChangeToken
        {
            private readonly RegistrationCountingSignal _signal;
            private readonly IChangeToken _token;

            public CountingChangeToken(RegistrationCountingSignal signal, IChangeToken token)
            {
                _signal = signal;
                _token = token;
            }

            public bool HasChanged => _token.HasChanged;

            public bool ActiveChangeCallbacks => _token.ActiveChangeCallbacks;

            public IDisposable RegisterChangeCallback(Action<object> callback, object state)
            {
                _signal.ActiveRegistrations++;
                return new CountingRegistration(_signal, _token.RegisterChangeCallback(callback, state));
            }
        }

        private sealed class CountingRegistration : IDisposable
        {
            private readonly RegistrationCountingSignal _signal;
            private readonly IDisposable _registration;

            public CountingRegistration(RegistrationCountingSignal signal, IDisposable registration)
            {
                _signal = signal;
                _registration = registration;
            }

            public void Dispose()
            {
                _signal.ActiveRegistrations--;
                _registration.Dispose();
            }
        }
    }

    private sealed class SourceStore
    {
        public int Value { get; set; }
    }

    private sealed class SourceOptions
    {
        public int Value { get; set; }
    }

    private sealed class DerivedOptions
    {
        public int Value { get; set; }
    }

    private sealed class TopOptions
    {
        public int Value { get; set; }
    }

    private sealed class ConfigureSourceOptions : IConfigureOptions<SourceOptions>
    {
        private readonly SourceStore _store;

        public ConfigureSourceOptions(SourceStore store) => _store = store;

        public void Configure(SourceOptions options) => options.Value = _store.Value;
    }

    private sealed class ConfigureDerivedOptions : IConfigureOptions<DerivedOptions>
    {
        private readonly IOptionsMonitor<SourceOptions> _sourceOptions;

        public ConfigureDerivedOptions(IOptionsMonitor<SourceOptions> sourceOptions) => _sourceOptions = sourceOptions;

        public void Configure(DerivedOptions options) => options.Value = _sourceOptions.CurrentValue.Value;
    }

    private sealed class ConfigureTopOptions : IConfigureOptions<TopOptions>
    {
        private readonly IOptionsMonitor<DerivedOptions> _derivedOptions;

        public ConfigureTopOptions(IOptionsMonitor<DerivedOptions> derivedOptions) => _derivedOptions = derivedOptions;

        public void Configure(TopOptions options) => options.Value = _derivedOptions.CurrentValue.Value;
    }
}
