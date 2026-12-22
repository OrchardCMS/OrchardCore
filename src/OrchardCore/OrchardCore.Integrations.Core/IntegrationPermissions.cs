using OrchardCore.Localization;
using OrchardCore.Security.Permissions;

namespace OrchardCore.Integrations;

/// <summary>
/// The permissions of the Integrations feature.
/// </summary>
public static class IntegrationPermissions
{
    /// <summary>
    /// Allows creating, configuring, enabling, disabling and deleting integrations.
    /// </summary>
    public static readonly Permission ManageIntegrations = new("ManageIntegrations", LocalizationSource.Create("Manage integrations", typeof(IntegrationPermissions)));
}
