using System.Linq;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using OrchardCore.Environment.Shell;
using OrchardCore.Tests.Apis.Context;
using OrchardCore.Workflows.Services;
using YesSql;

namespace OrchardCore.Benchmarks;

[MemoryDiagnoser]
public class WorkflowImportBenchmark
{
    private const string EventName = "ContentPublishedEvent";
    private const int EventCount = 100;

    private SiteContext _context;

    [GlobalSetup]
    public async Task SetupAsync()
    {
        _context = new SiteContext();
        await _context.InitializeAsync();

        await _context.UsingTenantScopeAsync(async scope =>
        {
            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
            var features = (await featuresManager.GetAvailableFeaturesAsync())
                .Where(feature => feature.Id == "OrchardCore.Workflows")
                .ToList();

            await featuresManager.UpdateFeaturesAsync([], features, force: true);
        });

        await _context.WaitForDeferredTasksAsync(default);

        // Warm the activity cache once before benchmarking.
        await _context.UsingTenantScopeAsync(async scope =>
        {
            var typeStore = scope.ServiceProvider.GetRequiredService<IWorkflowTypeStore>();
            var workflowStore = scope.ServiceProvider.GetRequiredService<IWorkflowStore>();

            _ = await typeStore.GetByStartActivityAsync(EventName);
            _ = await workflowStore.ListByActivityNameAsync(EventName);
        });
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _context?.Dispose();
    }

    [Benchmark(Baseline = true)]
    public Task LookupEvents_WithoutCache()
        => _context.UsingTenantScopeAsync(async scope =>
        {
            var session = scope.ServiceProvider.GetRequiredService<ISession>();
            var typeStore = new WorkflowTypeStore(
                session,
                Mock.Of<IWorkflowTypeVersionStore>(),
                Mock.Of<IWorkflowExecutionJournal>(),
                [],
                NullLogger<WorkflowTypeStore>.Instance);

            var workflowStore = new WorkflowStore(
                session,
                [],
                NullLogger<WorkflowStore>.Instance);

            for (var i = 0; i < EventCount; i++)
            {
                _ = await workflowStore.ListByActivityNameAsync(EventName, correlationId: $"item-{i}");
                _ = await typeStore.GetByStartActivityAsync(EventName);
            }
        });

    [Benchmark]
    public Task LookupEvents_WithCache()
        => _context.UsingTenantScopeAsync(async scope =>
        {
            var workflowStore = scope.ServiceProvider.GetRequiredService<IWorkflowStore>();
            var typeStore = scope.ServiceProvider.GetRequiredService<IWorkflowTypeStore>();

            for (var i = 0; i < EventCount; i++)
            {
                _ = await workflowStore.ListByActivityNameAsync(EventName, correlationId: $"item-{i}");
                _ = await typeStore.GetByStartActivityAsync(EventName);
            }
        });
}
