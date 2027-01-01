using OrchardCore.BackgroundJobs;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Tests.Apis.Context;

namespace OrchardCore.Tests.BackgroundJobs;

public class HttpBackgroundJobTests
{
    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(60);

    [Fact]
    public async Task ExecuteAfterEndOfRequest_BackgroundScopeActivatingTheTenant_ExecutesOnceTheTenantIsActivated()
    {
        using var context = await CreateContextAsync();

        await context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<IShellHost>()
            .ReleaseShellContextAsync(scope.ShellContext.Settings));

        var isActivated = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        HttpContext callerContext = null;
        HttpContext jobContext = null;

        // The scope that activates a tenant, and its deferred tasks, don't activate it themselves.
        await context.UsingTenantScopeAsync(async scope =>
        {
            Assert.False(scope.ShellContext.IsActivated);

            callerContext = SiteContext.HttpContextAccessor.HttpContext;

            await HttpBackgroundJob.ExecuteAfterEndOfRequestAsync("Test", jobScope =>
            {
                jobContext = SiteContext.HttpContextAccessor.HttpContext;
                isActivated.SetResult(jobScope.ShellContext.IsActivated);

                return Task.CompletedTask;
            });

            // The job doesn't take the context of the background work that starts it.
            Assert.NotNull(callerContext);
            Assert.Same(callerContext, SiteContext.HttpContextAccessor.HttpContext);
        }, activateShell: false);

        Assert.True(await isActivated.Task.WaitAsync(s_timeout, TestContext.Current.CancellationToken));
        Assert.NotNull(jobContext);
        Assert.NotSame(callerContext, jobContext);
    }

    [Fact]
    public async Task ExecuteAfterEndOfRequest_BackgroundScopeOfAnActivatedTenant_ExecutesWhenTheScopeEnds()
    {
        using var context = await CreateContextAsync();

        var executed = false;

        await context.UsingTenantScopeAsync(async scope =>
        {
            Assert.True(scope.ShellContext.IsActivated);

            await HttpBackgroundJob.ExecuteAfterEndOfRequestAsync("Test", _ =>
            {
                executed = true;

                return Task.CompletedTask;
            });

            Assert.False(executed);
        });

        Assert.True(executed);
    }

    private static async Task<SiteContext> CreateContextAsync()
    {
        var context = new SiteContext().WithRecipe("SaaS");
        await context.InitializeAsync();
        await context.WaitForHttpBackgroundJobsAsync(TestContext.Current.CancellationToken);

        return context;
    }
}
