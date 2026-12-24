using Microsoft.Extensions.DependencyInjection;
using OrchardCore.ArchiveLater.Drivers;
using OrchardCore.ArchiveLater.Indexes;
using OrchardCore.ArchiveLater.Models;
using OrchardCore.ArchiveLater.Services;
using OrchardCore.BackgroundTasks;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display.ContentDisplay;
using OrchardCore.ContentManagement.Handlers;
using OrchardCore.Data;
using OrchardCore.Data.Migration;
using OrchardCore.Liquid;
using OrchardCore.Modules;

namespace OrchardCore.ArchiveLater;

public sealed class Startup : StartupBase
{

    public override void ConfigureServices(IServiceCollection services)
    {
        services
            .AddContentPart<ArchiveLaterPart>()
            .UseDisplayDriver<ArchiveLaterPartDisplayDriver>();

        services.AddDataMigration<Migrations>();

        services.AddScoped<ArchiveLaterPartIndexProvider>();
        services.AddScoped<IScopedIndexProvider>(sp => sp.GetRequiredService<ArchiveLaterPartIndexProvider>());
        services.AddScoped<IContentHandler>(sp => sp.GetRequiredService<ArchiveLaterPartIndexProvider>());

        // The background task finds the content items that are due on every server; the job handles each of them once.
        services.AddSingleton<IBackgroundTask, ScheduledArchivingBackgroundTask>();
        services.AddJob<ArchiveLaterJob>(ArchiveLaterJob.Name, job =>
        {
            job.Title = ArchiveLaterLocalizationSources.JobTitle;
            job.Description = ArchiveLaterLocalizationSources.JobDescription;

            // A restart or a database that is not available for a moment doesn't hold up the content item. The job checks
            // again that it is due each time.
            job.MaxAttempts = 3;
        });
    }
}
