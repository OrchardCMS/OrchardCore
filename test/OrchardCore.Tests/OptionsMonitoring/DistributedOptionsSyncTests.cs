using Microsoft.Extensions.Caching.Distributed;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Builders;
using OrchardCore.Environment.Shell.Builders.Models;
using OrchardCore.Environment.Shell.Descriptor.Models;
using OrchardCore.Environment.Shell.Distributed;
using OrchardCore.Environment.Shell.Events;
using OrchardCore.Environment.Shell.Removing;

namespace OrchardCore.Tests.OptionsMonitoring;

/// <summary>
/// After the options of a tenant are updated, <see cref="IShellEvents.ReleasingAsync"/> is invoked without releasing the tenant.
/// </summary>
public class DistributedOptionsSyncTests
{
    private const string TenantName = "Tenant1";

    // Enough for the hosted service to check the distributed cache, which it does every second.
    private static readonly TimeSpan s_syncingPeriod = TimeSpan.FromSeconds(2.5);

    [Fact]
    public async Task ReleasingAsync_WithoutLocalRelease_ReleasesTenantOnlyOnOtherInstances()
    {
        var distributedCache = new SharedDistributedCache();

        var origin = new Instance(distributedCache);
        var other = new Instance(distributedCache);

        await origin.ShellHost.Object.ReleasingAsync(TenantName);
        await RunUntilAsync(() => !other.ReleasedTenants.IsEmpty, origin, other);

        Assert.Equal([TenantName], other.ReleasedTenants);
        Assert.Empty(origin.ReleasedTenants);
    }

    [Fact]
    public async Task ReleasingAsync_OnBothInstancesBeforeSyncing_ReleasesTenantOnBothInstances()
    {
        var distributedCache = new SharedDistributedCache();

        var origin = new Instance(distributedCache);
        var other = new Instance(distributedCache);

        // The other instance updates the options before it could sync the update of the first instance.
        await origin.ShellHost.Object.ReleasingAsync(TenantName);
        await other.ShellHost.Object.ReleasingAsync(TenantName);
        await RunUntilAsync(() => !origin.ReleasedTenants.IsEmpty && !other.ReleasedTenants.IsEmpty, origin, other);

        Assert.Equal([TenantName], origin.ReleasedTenants);
        Assert.Equal([TenantName], other.ReleasedTenants);
    }

    [Fact]
    public async Task ReleasingAsync_DistributedCacheCleared_DoesNotReleaseTenantLocally()
    {
        var distributedCache = new SharedDistributedCache();

        var origin = new Instance(distributedCache);
        var other = new Instance(distributedCache);

        await origin.ShellHost.Object.ReleasingAsync(TenantName);
        distributedCache.Clear();
        await origin.ShellHost.Object.ReleasingAsync(TenantName);
        await RunUntilAsync(() => !other.ReleasedTenants.IsEmpty, origin, other);

        Assert.Empty(origin.ReleasedTenants);
    }

    private static async Task RunUntilAsync(Func<bool> condition, params Instance[] instances)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        cts.CancelAfter(TimeSpan.FromSeconds(30));

        foreach (var instance in instances)
        {
            await instance.HostedService.StartAsync(cts.Token);
        }

        try
        {
            while (!condition())
            {
                await Task.Delay(100, cts.Token);
            }

            // Let all the instances sync again, to check that a tenant is not released more than expected.
            await Task.Delay(s_syncingPeriod, cts.Token);
        }
        finally
        {
            foreach (var instance in instances)
            {
                await instance.HostedService.StopAsync(CancellationToken.None);
            }
        }
    }

    private sealed class Instance
    {
        public Instance(IDistributedCache distributedCache)
        {
            var defaultContext = new ShellContext
            {
                Settings = new ShellSettings().AsDefaultShell().AsRunning(),
                Blueprint = new ShellBlueprint
                {
                    Descriptor = new ShellDescriptor
                    {
                        Features = [new ShellFeature("OrchardCore.Tenants.Distributed")],
                    },
                },
                ServiceProvider = new ServiceCollection().BuildServiceProvider(),
            };

            var tenantSettings = new ShellSettings { Name = TenantName }.AsRunning();

            var distributedServices = new ServiceCollection()
                .AddSingleton<DistributedShellMarkerService>()
                .AddSingleton(distributedCache);

            var shellContextFactory = new Mock<IShellContextFactory>();
            shellContextFactory
                .Setup(factory => factory.CreateDescribedContextAsync(It.IsAny<ShellSettings>(), It.IsAny<ShellDescriptor>()))
                .ReturnsAsync(() => new ShellContext
                {
                    Settings = defaultContext.Settings,
                    // Each context disposes its own service provider.
                    ServiceProvider = distributedServices.BuildServiceProvider(),
                });

            ShellHost.SetupAllProperties();
            ShellHost.Setup(host => host.TryGetShellContext(ShellSettings.DefaultShellName, out defaultContext)).Returns(true);
            ShellHost.Setup(host => host.GetAllSettings()).Returns([defaultContext.Settings, tenantSettings]);
            ShellHost
                .Setup(host => host.ReleaseShellContextAsync(It.IsAny<ShellSettings>(), false))
                .Callback<ShellSettings, bool>((settings, _) => ReleasedTenants.Enqueue(settings.Name))
                .Returns(Task.CompletedTask);

            HostedService = new DistributedShellHostedService(
                ShellHost.Object,
                shellContextFactory.Object,
                Mock.Of<IShellSettingsManager>(),
                Mock.Of<IShellRemovalManager>(),
                NullLogger<DistributedShellHostedService>.Instance);
        }

        public Mock<IShellHost> ShellHost { get; } = new();

        public DistributedShellHostedService HostedService { get; }

        public ConcurrentQueue<string> ReleasedTenants { get; } = [];
    }

    /// <summary>
    /// A distributed cache shared by the instances, which is not detected as a local memory cache.
    /// </summary>
    private sealed class SharedDistributedCache : IDistributedCache
    {
        private MemoryDistributedCache _cache = CreateCache();

        public void Clear() => _cache = CreateCache();

        public byte[] Get(string key) => _cache.Get(key);

        public Task<byte[]> GetAsync(string key, CancellationToken token = default) => _cache.GetAsync(key, token);

        public void Refresh(string key) => _cache.Refresh(key);

        public Task RefreshAsync(string key, CancellationToken token = default) => _cache.RefreshAsync(key, token);

        public void Remove(string key) => _cache.Remove(key);

        public Task RemoveAsync(string key, CancellationToken token = default) => _cache.RemoveAsync(key, token);

        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => _cache.Set(key, value, options);

        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
            => _cache.SetAsync(key, value, options, token);

        private static MemoryDistributedCache CreateCache() => new(Options.Create(new MemoryDistributedCacheOptions()));
    }
}
