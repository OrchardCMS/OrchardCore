using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using OrchardCore.Deployment.Remote.Endpoints;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OrchardCore.Admin;
using OrchardCore.Deployment.Remote;
using OrchardCore.Deployment.Remote.Services;
using OrchardCore.Deployment.Remote.Models;
using OrchardCore.Deployment.Remote.Drivers;
using OrchardCore.Deployment.Remote.ViewModels;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.FileStorage;
using OrchardCore.Modules;
using OrchardCore.RemoteManagement;
using OrchardCore.Navigation;
using OrchardCore.Security.Permissions;

namespace OrchardCore.Deployment;

public sealed class Startup : StartupBase
{
    public override void Configure(IApplicationBuilder app, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
    {
        RemoteDeploymentEndpoints.Map(routes);
        RemoteDeploymentTargetEndpoints.Map(routes);
    }

    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddHttpClient(RemoteDeploymentSender.HttpClientName, client => client.Timeout = TimeSpan.FromMinutes(2))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        services.AddScoped<RemoteDeploymentSender>();
        services.TryAddTransient<FileCreationService>();

        services.AddNavigationProvider<AdminMenu>();
        services.AddScoped<RemoteInstanceService>();
        services.AddScoped<RemoteClientService>();
        services.AddSingleton<IRemoteManagementCapabilityProvider, RemoteDeploymentCapabilityProvider>();
        services.AddScoped<IDeploymentTargetProvider, RemoteInstanceDeploymentTargetProvider>();
        services.AddPermissionProvider<Permissions>();

        // Build the rows of the remote instances and remote clients admin lists.
        services.AddDisplayDriver<RemoteInstance, RemoteInstanceDisplayDriver>();
        services.AddDisplayDriver<RemoteClient, RemoteClientDisplayDriver>();

        // Build the editors of the pages creating and editing a remote instance or a remote client.
        services.AddDisplayDriver<EditRemoteInstanceViewModel, EditRemoteInstanceDisplayDriver>();
        services.AddDisplayDriver<EditRemoteClientViewModel, EditRemoteClientDisplayDriver>();

    }
}
