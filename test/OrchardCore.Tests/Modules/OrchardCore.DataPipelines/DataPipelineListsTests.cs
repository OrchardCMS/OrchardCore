using AngleSharp.Html.Parser;
using OrchardCore.DataPipelines.Models;
using OrchardCore.DataPipelines.Services;
using OrchardCore.Environment.Shell;
using OrchardCore.Tests.Apis.Context;

namespace OrchardCore.Tests.Modules.OrchardCore.DataPipelines;

public sealed class DataPipelineListsTests
{
    [Fact]
    public async Task ListPipelines_Search_ReturnsTheMatchingPipelinesAndTheirCount()
    {
        // Arrange
        using var context = await CreateContextAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var manager = scope.ServiceProvider.GetRequiredService<DataPipelineManager>();

            foreach (var name in new[] { "Orders export", "Customers export", "Orders cleanup" })
            {
                await manager.CreateAsync(name, null, user: null);
            }
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var manager = scope.ServiceProvider.GetRequiredService<DataPipelineManager>();

            // Act
            var (orders, ordersCount) = await manager.ListAsync("orders", 0, 10);
            var (wildcard, _) = await manager.ListAsync("_rders", 0, 10);
            var (firstPage, allCount) = await manager.ListAsync(null, 0, 2);

            // Assert
            Assert.Equal(["Orders cleanup", "Orders export"], orders.Select(pipeline => pipeline.Name));
            Assert.Equal(2, ordersCount);
            Assert.Empty(wildcard);
            Assert.Empty(await manager.FindIdsAsync("_rders"));
            Assert.Equal(["Customers export", "Orders cleanup"], firstPage.Select(pipeline => pipeline.Name));
            Assert.Equal(3, allCount);
        });
    }

    [Fact]
    public async Task ListRuns_StatusAndSearch_ReturnTheMatchingRuns()
    {
        // Arrange
        using var context = await CreateContextAsync();
        var now = DateTime.UtcNow;

        await context.UsingTenantScopeAsync(async scope =>
        {
            var session = scope.ServiceProvider.GetRequiredService<YesSql.ISession>();
            var manager = scope.ServiceProvider.GetRequiredService<DataPipelineManager>();
            var orders = await manager.CreateAsync("Orders export", null, user: null);
            var customers = await manager.CreateAsync("Customers export", null, user: null);

            await session.SaveAsync(Run("orders-failed", orders, DataPipelineRunStatus.Failed, now.AddMinutes(-3)));
            await session.SaveAsync(Run("orders-succeeded", orders, DataPipelineRunStatus.Succeeded, now.AddMinutes(-2)));
            await session.SaveAsync(Run("customers-succeeded", customers, DataPipelineRunStatus.Succeeded, now.AddMinutes(-1)));
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var manager = scope.ServiceProvider.GetRequiredService<DataPipelineRunManager>();

            // Act
            var (succeeded, succeededCount) = await manager.ListAsync(new DataPipelineRunFilter { Status = DataPipelineRunStatus.Succeeded }, 0, 10);
            var (orders, _) = await manager.ListAsync(new DataPipelineRunFilter { Search = "orders" }, 0, 10);
            var (none, noneCount) = await manager.ListAsync(new DataPipelineRunFilter { Search = "invoices" }, 0, 10);

            // Assert
            Assert.Equal(["customers-succeeded", "orders-succeeded"], succeeded.Select(run => run.RunId));
            Assert.Equal(2, succeededCount);
            Assert.Equal(["orders-succeeded", "orders-failed"], orders.Select(run => run.RunId));
            Assert.Empty(none);
            Assert.Equal(0, noneCount);
        });
    }

    [Fact]
    public async Task PipelinesPage_Search_ListsTheMatchingPipelinesWithTheirActions()
    {
        // Arrange
        using var context = await CreateContextAsync();
        string ordersId = null;

        await context.UsingTenantScopeAsync(async scope =>
        {
            var manager = scope.ServiceProvider.GetRequiredService<DataPipelineManager>();
            ordersId = (await manager.CreateAsync("Orders export", null, user: null)).PipelineId;
            await manager.CreateAsync("Customers export", null, user: null);
        });

        // Act
        using var response = await context.Client.GetAsync("Admin/DataPipelines?q=orders", TestContext.Current.CancellationToken);

        // Assert
        response.EnsureSuccessStatusCode();
        using var document = new HtmlParser().ParseDocument(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        var item = Assert.Single(document.QuerySelectorAll("[data-pipeline-id]"));
        Assert.Equal(ordersId, item.GetAttribute("data-pipeline-id"));
        Assert.Equal("orders", document.QuerySelector("input[name=q]")?.GetAttribute("value"));

        // The secondary actions are in the Actions menu, as in the other lists of the admin.
        var actions = item.QuerySelectorAll(".dropdown-menu .dropdown-item").Select(action => action.TextContent.Trim()).ToList();
        Assert.Contains("Run history", actions);
        Assert.Contains("Delete", actions);
    }

    [Theory]
    [InlineData("List")]
    [InlineData("Grid")]
    public async Task RunsPage_Status_ListsTheMatchingRunsInTheLayout(string layout)
    {
        // Arrange
        using var context = await CreateContextAsync();
        var now = DateTime.UtcNow;

        await context.UsingTenantScopeAsync(async scope =>
        {
            var session = scope.ServiceProvider.GetRequiredService<YesSql.ISession>();
            var manager = scope.ServiceProvider.GetRequiredService<DataPipelineManager>();
            var orders = await manager.CreateAsync("Orders export", null, user: null);

            var failed = Run("orders-failed", orders, DataPipelineRunStatus.Failed, now.AddMinutes(-2));
            failed.Error = "The source could not be read.";

            await session.SaveAsync(failed);
            await session.SaveAsync(Run("orders-succeeded", orders, DataPipelineRunStatus.Succeeded, now.AddMinutes(-1)));
        });

        // Act
        using var response = await context.Client.GetAsync($"Admin/DataPipelines/Runs?status=Failed&layout={layout}", TestContext.Current.CancellationToken);

        // Assert
        response.EnsureSuccessStatusCode();
        using var document = new HtmlParser().ParseDocument(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        // The AdminList shape renders the rows, with the status filter at the end of its toolbar.
        var row = Assert.Single(document.QuerySelectorAll("[data-run-id]"));
        Assert.Equal("orders-failed", row.GetAttribute("data-run-id"));
        Assert.Contains("The source could not be read.", row.TextContent);
        Assert.Equal("Failed", document.QuerySelector("select[name=status] option[selected]")?.GetAttribute("value"));

        var actions = row.QuerySelectorAll(".dropdown-menu .dropdown-item").Select(action => action.TextContent.Trim()).ToList();
        Assert.Contains("Open the pipeline", actions);
        Assert.Contains("Run history of the pipeline", actions);
    }

    private static DataPipelineRun Run(string runId, DataPipeline pipeline, DataPipelineRunStatus status, DateTime queuedUtc)
    {
        return new()
        {
            RunId = runId,
            PipelineId = pipeline.PipelineId,
            PipelineName = pipeline.Name,
            Status = status,
            QueuedUtc = queuedUtc,
            CompletedUtc = status is DataPipelineRunStatus.Queued or DataPipelineRunStatus.Running ? null : queuedUtc,
        };
    }

    private static async Task<BlogContext> CreateContextAsync()
    {
        var context = new BlogContext();
        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
            var features = (await featuresManager.GetAvailableFeaturesAsync())
                .Where(feature => feature.Id == "OrchardCore.DataPipelines")
                .ToList();

            await featuresManager.UpdateFeaturesAsync([], features, force: true);
        });
        await DataPipelineTestSites.WaitForFeaturesAsync(context);

        return context;
    }
}
