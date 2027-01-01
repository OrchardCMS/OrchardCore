using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrchardCore.BackgroundTasks;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Scope;

namespace OrchardCore.BackgroundJobs;

public static class HttpBackgroundJob
{
    private static volatile int s_activeJobsCount;

    // Gets the number of active background jobs that are currently running. 
    internal static int ActiveJobsCount => s_activeJobsCount;

    /// <summary>
    /// Executes a background job in an isolated <see cref="ShellScope"/> after the current HTTP request is completed.
    /// </summary>
    public static Task ExecuteAfterEndOfRequestAsync(string jobName, Func<ShellScope, Task> job)
    {
        var scope = ShellScope.Current;

        // Allow a job to be triggered e.g. during a tenant setup, but later on only check if the tenant is running.
        if (!scope.ShellContext.Settings.IsRunning() && !scope.ShellContext.Settings.IsInitializing())
        {
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<ShellScope>>();
            logger.LogWarning(
                "Background job '{JobName}' was not executed because tenant '{TenantName}' is not running or initializing. Current state: {TenantState}.",
                jobName,
                scope.ShellContext.Settings.Name,
                scope.ShellContext.Settings.State);

            return Task.CompletedTask;
        }

        // Can't be executed outside of an http context.
        var httpContextAccessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();

        if (httpContextAccessor.HttpContext == null)
        {
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<ShellScope>>();
            logger.LogWarning(
                "Background job '{JobName}' was not executed because it requires an HTTP context. Tenant: '{TenantName}'",
                jobName,
                scope.ShellContext.Settings.Name);

            return Task.CompletedTask;
        }

        // A background context, such as the one of a background task or of a job run, has no request whose end
        // to wait for, and is released when its work ends, which can take longer than the timeout below: the job is
        // executed once the current scope ends, as it would be after a request.
        var isBackground = httpContextAccessor.HttpContext.Items.ContainsKey("IsBackground");

        // Except while the tenant is being activated: the requests wait for the current scope and its deferred tasks, so
        // the job is executed in its own flow, once the tenant is activated.
        var isActivating = scope.ShellContext.Settings.IsRunning() && !scope.ShellContext.IsActivated;

        if (isBackground && !isActivating)
        {
            ShellScope.AddDeferredTask(async scope =>
            {
                try
                {
                    await job(scope);
                }
                catch (Exception ex)
                {
                    scope.ServiceProvider.GetRequiredService<ILogger<ShellScope>>().LogError(
                        ex,
                        "Error while executing the background job '{JobName}' after the end of the background work on tenant '{TenantName}'.",
                        jobName,
                        scope.ShellContext.Settings.Name);
                }
            });

            return Task.CompletedTask;
        }

        // Record the current logged in user.
        var userPrincipal = httpContextAccessor.HttpContext.User.Clone();

        // Increment the active jobs count to track the number of background jobs running.
        Interlocked.Increment(ref s_activeJobsCount);

        // Fire and forget in an isolated child scope.
        _ = UsingIsolatedScopeAsync(scope, isBackground, async scope =>
        {
            scope.RegisterBeforeDispose(scope =>
            {
                // Decrement the active jobs count when the job is disposed.
                Interlocked.Decrement(ref s_activeJobsCount);
            }, true);

            var timeoutTask = Task.Delay(60_000);

            // Wait for the current 'HttpContext' to be released with a timeout of 60s.
            while (httpContextAccessor.HttpContext != null)
            {
                await Task.Delay(100);

                if (timeoutTask.IsCompleted)
                {
                    var logger = scope.ServiceProvider.GetRequiredService<ILogger<ShellScope>>();
                    logger.LogWarning(
                        "Background job '{JobName}' timed out waiting for HTTP context to be released after 60 seconds on tenant '{TenantName}'. Job will be skipped.",
                        jobName,
                        scope.ShellContext.Settings.Name);

                    return;
                }
            }

            // Retrieve the shell context that may have been reloaded.
            var shellHost = scope.ServiceProvider.GetRequiredService<IShellHost>();
            var shellContext = await shellHost.GetOrCreateShellContextAsync(scope.ShellContext.Settings);

            // Can't be executed e.g. if a tenant setup failed.
            if (!shellContext.Settings.IsRunning())
            {
                var logger = scope.ServiceProvider.GetRequiredService<ILogger<ShellScope>>();
                logger.LogWarning(
                    "Background job '{JobName}' was not executed because tenant '{TenantName}' is no longer running after context reload. Current state: {TenantState}.",
                    jobName,
                    shellContext.Settings.Name,
                    shellContext.Settings.State);

                return;
            }

            // Create a new 'HttpContext' to be used in the background.
            httpContextAccessor.HttpContext = shellContext.CreateHttpContext();

            // Restore the current user.
            httpContextAccessor.HttpContext.User = userPrincipal;

            // Use a new scope as the shell context may have been reloaded.
            await ShellScope.UsingChildScopeAsync(async scope =>
            {
                var logger = scope.ServiceProvider.GetRequiredService<ILogger<ShellScope>>();

                try
                {
                    await job(scope);
                }
                catch (Exception ex)
                {
                    logger.LogError(
                        ex,
                        "Error while executing the background job '{JobName}' after the end of the request on tenant '{TenantName}'.",
                        jobName,
                        scope.ShellContext.Settings.Name);
                }
            });

            // Clear the 'HttpContext' for this async flow.
            httpContextAccessor.HttpContext = null;
        });

        return Task.CompletedTask;
    }

    private static Task UsingIsolatedScopeAsync(ShellScope scope, bool isBackground, Func<ShellScope, Task> execute)
    {
        if (!isBackground)
        {
            return ShellScope.UsingChildScopeAsync(execute);
        }

        var shellHost = scope.ServiceProvider.GetRequiredService<IShellHost>();
        var shellSettings = scope.ShellContext.Settings;

        // Don't let the job inherit the background context, which is still used, and which it would wait for.
        using (ExecutionContext.SuppressFlow())
        {
            return Task.Run(async () => await (await shellHost.GetScopeAsync(shellSettings)).UsingAsync(execute));
        }
    }

    /// <summary>
    /// Executes a background job in an isolated <see cref="ShellScope"/> after the current HTTP request is completed.
    /// </summary>
    public static Task ExecuteAfterEndOfRequestAsync<T1>(string jobName, T1 item1, Func<ShellScope, T1, Task> job)
        => ExecuteAfterEndOfRequestAsync(jobName, scope => job(scope, item1));

    /// <summary>
    /// Executes a background job in an isolated <see cref="ShellScope"/> after the current HTTP request is completed.
    /// </summary>
    public static Task ExecuteAfterEndOfRequestAsync<T1, T2>(string jobName, T1 item1, T2 item2, Func<ShellScope, T1, T2, Task> job)
        => ExecuteAfterEndOfRequestAsync(jobName, scope => job(scope, item1, item2));

    /// <summary>
    /// Executes a background job in an isolated <see cref="ShellScope"/> after the current HTTP request is completed.
    /// </summary>
    public static Task ExecuteAfterEndOfRequestAsync<T1, T2, T3>(string jobName, T1 item1, T2 item2, T3 item3, Func<ShellScope, T1, T2, T3, Task> job)
        => ExecuteAfterEndOfRequestAsync(jobName, scope => job(scope, item1, item2, item3));

    /// <summary>
    /// Executes a background job in an isolated <see cref="ShellScope"/> after the current HTTP request is completed.
    /// </summary>
    public static Task ExecuteAfterEndOfRequestAsync<T1, T2, T3, T4>(string jobName, T1 item1, T2 item2, T3 item3, T4 item4, Func<ShellScope, T1, T2, T3, T4, Task> job)
        => ExecuteAfterEndOfRequestAsync(jobName, scope => job(scope, item1, item2, item3, item4));

    /// <summary>
    /// Executes a background job in an isolated <see cref="ShellScope"/> after the current HTTP request is completed.
    /// </summary>
    public static Task ExecuteAfterEndOfRequestAsync<T1, T2, T3, T4, T5>(string jobName, T1 item1, T2 item2, T3 item3, T4 item4, T5 item5, Func<ShellScope, T1, T2, T3, T4, T5, Task> job)
        => ExecuteAfterEndOfRequestAsync(jobName, scope => job(scope, item1, item2, item3, item4, item5));
}
