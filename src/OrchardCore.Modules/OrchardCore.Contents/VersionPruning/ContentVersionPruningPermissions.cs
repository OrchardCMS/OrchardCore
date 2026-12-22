using OrchardCore.Localization;
using OrchardCore.Security.Permissions;

namespace OrchardCore.Contents.VersionPruning;

public static class ContentVersionPruningPermissions
{
    public static readonly Permission ManageContentVersionPruningSettings = new(
        "ManageContentVersionPruningSettings",
        LocalizationSource.Create("Manage content version pruning settings", typeof(ContentVersionPruningPermissions)));
}
