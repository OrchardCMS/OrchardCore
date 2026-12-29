using OrchardCore.Data.Migration.Records;
using OrchardCore.Environment.Shell;
using OrchardCore.Security;
using OrchardCore.Security.Permissions;
using OrchardCore.Security.Services;
using OrchardCore.Tests.Apis.Context;
using ISession = YesSql.ISession;
using LiquidPermissions = OrchardCore.Liquid.Permissions;

namespace OrchardCore.Tests.Modules.OrchardCore.Liquid;

public class PermissionMigrationsTests
{
    private const string MigrationClass = "OrchardCore.Liquid.PermissionMigrations";
    private const string PreviewMigrationClass = "OrchardCore.Liquid.DataMigrations.PermissionMigrations";

    // A site upgraded from 3.0.1 has no record, while one set up on a 4.0 preview has the record of the previous class name.
    [Theory]
    [InlineData(null, true)]
    [InlineData(PreviewMigrationClass, false)]
    [InlineData(MigrationClass, false)]
    public async Task Migrate_EditorWithoutPermission_IsGrantedOnlyOnce(string recordedClass, bool isGranted)
    {
        using var context = new SiteContext();
        await context.InitializeAsync();

        ShellSettings shellSettings = null;

        await context.UsingTenantScopeAsync(async scope =>
        {
            shellSettings = scope.ShellContext.Settings;

            var editor = await GetEditorAsync(scope.ServiceProvider);
            editor.RoleClaims.RemoveAll(IsLiquidPermission);
            await scope.ServiceProvider.GetRequiredService<IRoleStore<IRole>>().UpdateAsync(editor, TestContext.Current.CancellationToken);

            var session = scope.ServiceProvider.GetRequiredService<ISession>();
            var record = await session.Query<DataMigrationRecord>().FirstOrDefaultAsync(TestContext.Current.CancellationToken);
            var migration = Assert.Single(record.DataMigrations, migration => migration.DataMigrationClass == MigrationClass);

            if (recordedClass is null)
            {
                record.DataMigrations.Remove(migration);
            }
            else
            {
                migration.DataMigrationClass = recordedClass;
            }

            await session.SaveAsync(record);
        });

        // The migrations that are out of date run when the tenant restarts.
        await SiteContext.ShellHost.ReleaseShellContextAsync(shellSettings);
        await context.UsingTenantScopeAsync(_ => Task.CompletedTask);
        await context.WaitForDeferredTasksAsync(TestContext.Current.CancellationToken);

        await context.UsingTenantScopeAsync(async scope =>
        {
            var editor = await GetEditorAsync(scope.ServiceProvider);
            Assert.Equal(isGranted, editor.RoleClaims.Exists(IsLiquidPermission));

            var session = scope.ServiceProvider.GetRequiredService<ISession>();
            var record = await session.Query<DataMigrationRecord>().FirstOrDefaultAsync(TestContext.Current.CancellationToken);
            Assert.Single(record.DataMigrations, migration => migration.DataMigrationClass == MigrationClass && migration.Version == 1);
        });
    }

    private static async Task<Role> GetEditorAsync(IServiceProvider serviceProvider)
    {
        var roles = await serviceProvider.GetRequiredService<IRoleService>().GetRolesAsync();

        return roles.OfType<Role>().Single(role => role.RoleName == OrchardCoreConstants.Roles.Editor);
    }

    private static bool IsLiquidPermission(RoleClaim claim)
        => claim.ClaimType == Permission.ClaimType && claim.ClaimValue == LiquidPermissions.ManageLiquidTemplates.Name;
}
