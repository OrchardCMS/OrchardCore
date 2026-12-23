using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Http;
using OrchardCore.Environment.Shell.Configuration;
using OrchardCore.Workflows.Http.Activities;
using OrchardCore.Workflows.Http.Models;
using OrchardCore.Workflows.Http.Services;

namespace Microsoft.Extensions.DependencyInjection;

internal static class HttpRequestTaskServiceCollectionExtensions
{
    /// <summary>
    /// Adds the options of the HTTP Request task, and the <see cref="HttpClient"/> it uses when its hosts are restricted.
    /// </summary>
    public static IServiceCollection AddHttpRequestTaskAllowedHosts(this IServiceCollection services)
    {
        services.AddOptions<HttpRequestTaskOptions>()
            .Configure<IShellConfiguration>((options, shellConfiguration) =>
            {
                // The 'OrchardCore_Workflows' section is deprecated and will be removed in a future major version, use 'Workflows' instead.
                var section = shellConfiguration.GetSectionCompat("Workflows:HttpRequestTask", "OrchardCore_Workflows:HttpRequestTask");

                // The entries aren't bound, as the binder ignores a single value and can ignore blank entries, which would leave
                // the hosts unrestricted instead of allowing none.
                var allowedHosts = section.GetSection(nameof(HttpRequestTaskOptions.AllowedHosts));

                options.AllowedHosts = string.IsNullOrWhiteSpace(allowedHosts.Value)
                    ? allowedHosts.GetChildren().Select(entry => entry.Value ?? string.Empty).ToArray()
                    : allowedHosts.Value.Split(';');
            });

        services.AddSingleton<HttpRequestTaskAllowedHosts>();
        services.AddHttpClient(HttpRequestTask.HttpClientName);

        // Applied after every other configuration of the client, so that none can enable the automatic redirects, and that the
        // hosts are checked last, on the request that is sent.
        services.PostConfigure<HttpClientFactoryOptions>(HttpRequestTask.HttpClientName, options =>
        {
            options.HttpMessageHandlerBuilderActions.Add(builder =>
            {
                HttpRequestTaskAllowedHostsHandler.DisableAutoRedirect(builder.PrimaryHandler);

                builder.AdditionalHandlers.Add(ActivatorUtilities.CreateInstance<HttpRequestTaskAllowedHostsHandler>(builder.Services));
            });
        });

        return services;
    }
}
