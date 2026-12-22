using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Data.Migration;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.Modules;
using OrchardCore.Navigation;
using OrchardCore.Queries.Core;
using OrchardCore.Queries.Services;
using OrchardCore.Queries.Sql.Drivers;
using OrchardCore.Queries.Sql.Migrations;
using OrchardCore.Queries.Sql.Services;
using OrchardCore.Queries.Sql.ViewModels;
using OrchardCore.Security.Permissions;

namespace OrchardCore.Queries.Sql;

/// <summary>
/// These services are registered on the tenant service collection.
/// </summary>
[Feature("OrchardCore.Queries.Sql")]
public sealed class Startup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddPermissionProvider<Permissions>();
        services.AddSingleton<SqlLiquidOutputExpressionDetector>();
        services.AddDisplayDriver<Query, SqlQueryDisplayDriver>();

        // Builds the editor of the SQL query runner.
        services.AddDisplayDriver<AdminQueryViewModel, SqlQueryRunnerDisplayDriver>();
        services.AddQuerySource<SqlQuerySource>(SqlQuerySource.SourceName);

        services.AddNavigationProvider<AdminMenu>();
        services.AddDataMigration<SqlQueryMigrations>();
        services.AddScoped<IQueryHandler, SqlQueryHandler>();
        services.AddScoped<IQuerySourceApiDescriptorProvider, SqlQuerySourceApiDescriptorProvider>();
    }
}
