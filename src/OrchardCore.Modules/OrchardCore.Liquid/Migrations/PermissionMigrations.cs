using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Data.Migration;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Security;
using OrchardCore.Security.Services;
using YesSql;
using DataMigrationRecord = OrchardCore.Data.Migration.Records.DataMigrationRecord;
using ISession = YesSql.ISession;

namespace OrchardCore.Liquid;

internal sealed class PermissionMigrations : DataMigration
{
    // The name of this class in the 4.0 previews, before it took the one released in 3.0.2.
    private const string PreviewMigrationClass = "OrchardCore.Liquid.DataMigrations.PermissionMigrations";

    private const string PreviousEditorDescription = "Grants users the ability to edit existing content.";
    private const string EditorDescription = "Grants users the ability to edit content and Liquid templates.";

    private readonly ShellSettings _shellSettings;
    private readonly ISession _session;

    public PermissionMigrations(ShellSettings shellSettings, ISession session)
    {
        _shellSettings = shellSettings;
        _session = session;
    }

    public async Task<int> CreateAsync()
    {
        // The permission isn't granted again to a role from which it was removed since the migration ran under its previous name.
        if (!_shellSettings.IsInitializing() && !await HasRunInPreviewAsync())
        {
            ShellScope.AddDeferredTask(GrantEditorPermissionAsync);
        }

        return 1;
    }

    private async Task<bool> HasRunInPreviewAsync()
    {
        var record = await _session.Query<DataMigrationRecord>().FirstOrDefaultAsync();

        return record is not null && record.DataMigrations.Exists(migration =>
            migration.Version.HasValue &&
            string.Equals(migration.DataMigrationClass, PreviewMigrationClass, StringComparison.Ordinal));
    }

    private static async Task GrantEditorPermissionAsync(ShellScope shellScope)
    {
        var roleService = shellScope.ServiceProvider.GetService<IRoleService>();
        var roleStore = shellScope.ServiceProvider.GetService<IRoleStore<IRole>>();

        if (roleService is null || roleStore is null)
        {
            return;
        }

        var editor = (await roleService.GetRolesAsync())
            .OfType<Role>()
            .FirstOrDefault(role => string.Equals(
                role.RoleName,
                OrchardCoreConstants.Roles.Editor,
                StringComparison.OrdinalIgnoreCase));

        if (editor is null)
        {
            return;
        }

        var changed = false;

        if (!editor.RoleClaims.Any(claim =>
            string.Equals(claim.ClaimType, OrchardCore.Security.Permissions.Permission.ClaimType, StringComparison.Ordinal) &&
            string.Equals(claim.ClaimValue, Permissions.ManageLiquidTemplates.Name, StringComparison.OrdinalIgnoreCase)))
        {
            editor.RoleClaims.Add(RoleClaim.Create(Permissions.ManageLiquidTemplates.Name));
            changed = true;
        }

        // Don't overwrite a description that was customized.
        if (string.IsNullOrEmpty(editor.RoleDescription) ||
            string.Equals(editor.RoleDescription, PreviousEditorDescription, StringComparison.Ordinal))
        {
            editor.RoleDescription = EditorDescription;
            changed = true;
        }

        if (!changed)
        {
            return;
        }

        await roleStore.UpdateAsync(editor, CancellationToken.None);
    }
}
