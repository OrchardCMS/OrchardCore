using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using OrchardCore.Entities;
using OrchardCore.Environment.Extensions;
using OrchardCore.Integrations;
using OrchardCore.Integrations.Handlers;
using OrchardCore.Integrations.Models;
using OrchardCore.Integrations.Services;
using OrchardCore.Modules;
using OrchardCore.Modules.Manifest;

namespace OrchardCore.Tests.Modules.OrchardCore.Integrations;

public class IntegrationManagerTests
{
    private const string ProviderName = "Test.Provider";

    [Fact]
    public async Task NewAsync_WithData_PopulatesTheIntegration()
    {
        var (manager, _) = CreateManager();

        var integration = await manager.NewAsync(ProviderName, new JsonObject
        {
            ["Name"] = " Marketing ",
            ["IsEnabled"] = false,
            ["Properties"] = new JsonObject
            {
                ["TestSettings"] = new JsonObject { ["Host"] = "smtp.example.com" },
            },
        });

        Assert.False(string.IsNullOrEmpty(integration.Id));
        Assert.Equal(ProviderName, integration.ProviderName);
        Assert.Equal("Marketing", integration.Name);
        Assert.False(integration.IsEnabled);
        Assert.Equal("smtp.example.com", integration.GetOrCreate<TestSettings>().Host);
    }

    [Fact]
    public async Task ValidateAsync_DuplicateNameIgnoringCase_Fails()
    {
        var (manager, store) = CreateManager();

        await store.SaveAsync(new Integration { Id = "a", Name = "Marketing", ProviderName = ProviderName });

        var integration = await manager.NewAsync(ProviderName);
        integration.Name = "MARKETING";

        var result = await manager.ValidateAsync(integration);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Errors, error => error.MemberNames.Contains(nameof(Integration.Name)));
    }

    [Fact]
    public async Task ValidateAsync_MissingName_Fails()
    {
        var (manager, _) = CreateManager();

        var integration = await manager.NewAsync(ProviderName);

        Assert.False((await manager.ValidateAsync(integration)).Succeeded);
    }

    [Fact]
    public async Task FindByIdAsync_ReturnsACopyThatDoesNotChangeTheStoredIntegration()
    {
        var (manager, store) = CreateManager();

        await store.SaveAsync(new Integration { Id = "a", Name = "Marketing", ProviderName = ProviderName });

        var copy = await manager.FindByIdAsync("a");
        copy.Name = "Changed";
        copy.Put(new TestSettings { Host = "changed" });

        var stored = await store.FindByIdAsync("a");
        Assert.Equal("Marketing", stored.Name);
        Assert.False(stored.Has<TestSettings>());
    }

    [Fact]
    public async Task CreateUpdateDeleteAsync_InvokeTheHandlers()
    {
        var handler = new RecordingHandler();
        var (manager, store) = CreateManager(handler);

        var integration = await manager.NewAsync(ProviderName);
        integration.Name = "Marketing";

        await manager.CreateAsync(integration);
        await manager.UpdateAsync(integration);
        await manager.DeleteAsync(integration);

        Assert.Equal(new[] { "Creating", "Created", "Updating", "Updated", "Deleting", "Deleted" }, handler.Events);
        Assert.Empty(await store.GetAllAsync());
    }

    [Fact]
    public async Task ValidateAsync_SecondIntegrationOfASingleInstanceProvider_Fails()
    {
        var (manager, _) = CreateManagerWithInstanceRules();

        var first = await manager.NewAsync("Test.Single");
        first.Name = "First";
        Assert.True((await manager.ValidateAsync(first)).Succeeded);
        await manager.CreateAsync(first);

        // The integration it already has can still be saved.
        Assert.True((await manager.ValidateAsync(first)).Succeeded);

        var second = await manager.NewAsync("Test.Single");
        second.Name = "Second";

        var result = await manager.ValidateAsync(second);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Errors, error => error.MemberNames.Contains(nameof(Integration.ProviderName)));
    }

    [Fact]
    public async Task ValidateAsync_ExistingIntegrationOfASingleInstanceProviderWithSeveralIntegrations_Succeeds()
    {
        var (manager, store) = CreateManagerWithInstanceRules();

        // Integrations created before the provider became single-instance.
        var first = await manager.NewAsync("Test.Single");
        first.Name = "First";
        await store.SaveAsync(first);

        var second = await manager.NewAsync("Test.Single");
        second.Name = "Second";
        await store.SaveAsync(second);

        var existing = await manager.FindByIdAsync(first.Id);
        existing.Name = "First renamed";

        Assert.True((await manager.ValidateAsync(existing)).Succeeded);
    }

    [Fact]
    public async Task ValidateAsync_SecondIntegrationOfAMultipleInstanceProvider_Succeeds()
    {
        var (manager, _) = CreateManagerWithInstanceRules();

        foreach (var name in new[] { "First", "Second" })
        {
            var integration = await manager.NewAsync("Test.Multiple");
            integration.Name = name;

            Assert.True((await manager.ValidateAsync(integration)).Succeeded);
            await manager.CreateAsync(integration);
        }
    }

    private static (IIntegrationManager Manager, IIntegrationStore Store) CreateManagerWithInstanceRules()
    {
        var store = new InMemoryIntegrationStore();

        var extensionManager = new Mock<IExtensionManager>();
        extensionManager.Setup(m => m.GetFeatures()).Returns(
        [
            IntegrationProviderManagerTests.CreateFeature("Test.Single", new IntegrationProviderAttribute { Id = "Test.Single", Name = "Single", IntegrationTypes = ["Test"] }),
            IntegrationProviderManagerTests.CreateFeature("Test.Multiple", new IntegrationProviderAttribute { Id = "Test.Multiple", Name = "Multiple", IntegrationTypes = ["Test"], AllowMultipleInstances = true }),
        ]);

        var handlers = new IIntegrationHandler[]
        {
            new DefaultIntegrationHandler(store, new HttpContextAccessor(), Mock.Of<IClock>(), new PassThroughStringLocalizer<DefaultIntegrationHandler>()),
            new SingleInstanceIntegrationHandler(store, extensionManager.Object, new PassThroughStringLocalizer<SingleInstanceIntegrationHandler>()),
        };

        return (new DefaultIntegrationManager(store, handlers, NullLogger<DefaultIntegrationManager>.Instance), store);
    }

    internal static (IIntegrationManager Manager, IIntegrationStore Store) CreateManager(params IIntegrationHandler[] handlers)
    {
        var store = new InMemoryIntegrationStore();


        var clock = new Mock<IClock>();
        clock.SetupGet(c => c.UtcNow).Returns(new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc));

        var defaultHandler = new DefaultIntegrationHandler(store, new HttpContextAccessor(), clock.Object, new PassThroughStringLocalizer<DefaultIntegrationHandler>());

        var manager = new DefaultIntegrationManager(store, [defaultHandler, .. handlers], NullLogger<DefaultIntegrationManager>.Instance);

        return (manager, store);
    }

    public sealed class TestSettings
    {
        public string Host { get; set; }
    }

    private sealed class RecordingHandler : IntegrationHandlerBase
    {
        public List<string> Events { get; } = [];

        public override Task CreatingAsync(global::OrchardCore.Infrastructure.Entities.CreatingContext<Integration> context) => Record("Creating");

        public override Task CreatedAsync(global::OrchardCore.Infrastructure.Entities.CreatedContext<Integration> context) => Record("Created");

        public override Task UpdatingAsync(global::OrchardCore.Infrastructure.Entities.UpdatingContext<Integration> context) => Record("Updating");

        public override Task UpdatedAsync(global::OrchardCore.Infrastructure.Entities.UpdatedContext<Integration> context) => Record("Updated");

        public override Task DeletingAsync(global::OrchardCore.Infrastructure.Entities.DeletingContext<Integration> context) => Record("Deleting");

        public override Task DeletedAsync(global::OrchardCore.Infrastructure.Entities.DeletedContext<Integration> context) => Record("Deleted");

        private Task Record(string name)
        {
            Events.Add(name);

            return Task.CompletedTask;
        }
    }

    internal sealed class InMemoryIntegrationStore : IIntegrationStore
    {
        private readonly Dictionary<string, Integration> _integrations = [];

        public Task<IReadOnlyCollection<Integration>> GetAllAsync()
            => Task.FromResult<IReadOnlyCollection<Integration>>(_integrations.Values.ToArray());

        public Task<Integration> FindByIdAsync(string id)
            => Task.FromResult(id is not null && _integrations.TryGetValue(id, out var integration) ? integration : null);

        public Task SaveAsync(Integration integration)
        {
            // Stores a copy, as the document of the default store does.
            _integrations[integration.Id] = integration.Clone();

            return Task.CompletedTask;
        }

        public Task<bool> DeleteAsync(string id)
            => Task.FromResult(_integrations.Remove(id));
    }
}
