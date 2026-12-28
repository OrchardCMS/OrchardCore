using Microsoft.Extensions.DependencyInjection;
using OrchardCore.ContentManagement.Display.ContentDisplay;
using OrchardCore.Localization.Data;
using OrchardCore.Modules;
using OrchardCore.Workflows.Helpers;
using OrchardCore.Workflows.UserTasks.Activities;
using OrchardCore.Workflows.UserTasks.Drivers;
using OrchardCore.Workflows.UserTasks.Services;

namespace OrchardCore.Workflows.UserTasks;

[RequireFeatures("OrchardCore.Workflows", "OrchardCore.Contents", "OrchardCore.Roles")]
public sealed class Startup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<IContentDisplayDriver, UserTaskEventContentDriver>();
        services.AddActivity<UserTaskEvent, UserTaskEventDisplayDriver>(activity => activity.Icon = "fa-solid fa-user-check");
    }
}

[RequireFeatures("OrchardCore.Workflows", "OrchardCore.Contents", "OrchardCore.Roles", "OrchardCore.DataLocalization")]
public sealed class DataLocalizationStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<ILocalizationDataProvider, UserTaskActionsLocalizationDataProvider>();
    }
}
