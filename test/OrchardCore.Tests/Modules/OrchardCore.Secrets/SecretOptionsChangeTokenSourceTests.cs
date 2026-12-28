using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using OrchardCore.Environment.Cache;
using OrchardCore.Secrets;
using OrchardCore.Secrets.Services;

namespace OrchardCore.Tests.Modules.OrchardCore.Secrets;

public class SecretOptionsChangeTokenSourceTests
{
    [Fact]
    public async Task OptionsMonitor_SecretChanged_RebuildsTheDefaultOptions()
    {
        var secret = new SecretHolder { Value = "old" };
        var services = CreateServices(secret, withSecrets: true);
        services.Configure<TestOptions>(options => options.Secret = secret.Value);
        services.AddSecretOptionsChangeTokenSource<TestOptions>();
        using var provider = services.BuildServiceProvider();
        var monitor = provider.GetRequiredService<IOptionsMonitor<TestOptions>>();

        Assert.Equal("old", monitor.CurrentValue.Secret);

        secret.Value = "new";
        await provider.GetRequiredService<ISecretChangeTokenProvider>().NotifyChangedAsync();

        Assert.Equal("new", monitor.CurrentValue.Secret);
    }

    [Fact]
    public async Task OptionsMonitor_SecretChanged_RebuildsTheNamedOptions()
    {
        var secret = new SecretHolder { Value = "old" };
        var services = CreateServices(secret, withSecrets: true);
        services.Configure<TestOptions>("Scheme", options => options.Secret = secret.Value);
        services.AddSecretOptionsChangeTokenSource<TestOptions>("Scheme");
        using var provider = services.BuildServiceProvider();
        var monitor = provider.GetRequiredService<IOptionsMonitor<TestOptions>>();

        Assert.Equal("old", monitor.Get("Scheme").Secret);

        secret.Value = "new";
        await provider.GetRequiredService<ISecretChangeTokenProvider>().NotifyChangedAsync();

        Assert.Equal("new", monitor.Get("Scheme").Secret);
    }

    [Fact]
    public void GetChangeToken_SecretsNotEnabled_ReturnsATokenThatNeverChanges()
    {
        var services = CreateServices(new SecretHolder(), withSecrets: false);
        services.AddSecretOptionsChangeTokenSource<TestOptions>();
        using var provider = services.BuildServiceProvider();

        var source = Assert.Single(provider.GetServices<IOptionsChangeTokenSource<TestOptions>>());

        Assert.Same(NullChangeToken.Singleton, source.GetChangeToken());
    }

    [Fact]
    public void AddSecretOptionsChangeTokenSource_CalledTwice_RegistersTheDefaultSourceOnce()
    {
        var services = new ServiceCollection();

        services.AddSecretOptionsChangeTokenSource<TestOptions>();
        services.AddSecretOptionsChangeTokenSource<TestOptions>();

        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IOptionsChangeTokenSource<TestOptions>));
    }

    private static ServiceCollection CreateServices(SecretHolder secret, bool withSecrets)
    {
        var services = new ServiceCollection();
        services.AddOptions();
        services.AddSingleton(secret);

        if (withSecrets)
        {
            services.AddSingleton<ISignal, Signal>();
            services.AddSingleton<ISecretChangeTokenProvider, SecretChangeTokenProvider>();
        }

        return services;
    }

    private sealed class SecretHolder
    {
        public string Value { get; set; }
    }

    private sealed class TestOptions
    {
        public string Secret { get; set; }
    }
}
