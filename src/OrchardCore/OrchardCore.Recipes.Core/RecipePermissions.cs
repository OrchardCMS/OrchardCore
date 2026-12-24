using OrchardCore.Localization;
using OrchardCore.Security.Permissions;

namespace OrchardCore.Recipes;

public static class RecipePermissions
{
    public static readonly Permission ManageRecipes = new Permission("ManageRecipes", LocalizationSource.Create("Manage recipes", typeof(RecipePermissions)), isSecurityCritical: true);
}
