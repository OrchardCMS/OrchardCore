using System.Globalization;
using OrchardCore.Localization;
using OrchardCore.Security.Permissions;

namespace OrchardCore.DataLocalization;

/// <summary>
/// Provides the permissions of the UI translations, which are separate from the ones of the dynamic translations.
/// </summary>
/// <remarks>
/// Managing UI translations is security critical, since they replace the texts of the code, including the ones that
/// some components render as HTML.
/// </remarks>
public sealed class UILocalizationPermissions : IPermissionProvider
{
    /// <summary>
    /// Permission to edit and import the UI translations of all cultures.
    /// </summary>
    public static readonly Permission ManageUITranslations =
        new("ManageUITranslations", LocalizationSource.Create<UILocalizationPermissions>("Manage all UI translations"), isSecurityCritical: true);

    /// <summary>
    /// Read-only permission to view and export the UI translations of all cultures.
    /// Implied by <see cref="ManageUITranslations"/>.
    /// </summary>
    public static readonly Permission ViewUITranslations =
        new("ViewUITranslations", LocalizationSource.Create<UILocalizationPermissions>("View UI translations"), [ManageUITranslations]);

    // Declared after 'ManageUITranslations', as static fields are initialized in order.
    private static readonly PermissionTemplate s_manageUITranslationsForCulture =
        new("ManageUITranslations_{0}", LocalizationSource.Create<UILocalizationPermissions>("Manage {0} UI translations"), ManageUITranslations)
        {
            IsSecurityCritical = true,
        };

    private readonly ILocalizationService _localizationService;

    public UILocalizationPermissions(ILocalizationService localizationService)
    {
        _localizationService = localizationService;
    }

    /// <summary>
    /// Creates the permission to view, edit, import and export the UI translations of a culture.
    /// </summary>
    /// <param name="cultureName">The culture name (e.g., "fr-FR").</param>
    /// <returns>The permission to manage the UI translations of the culture.</returns>
    public static Permission CreateCulturePermission(string cultureName)
    {
        ArgumentException.ThrowIfNullOrEmpty(cultureName);

        return s_manageUITranslationsForCulture.CreateDynamicPermission(cultureName, CultureInfo.GetCultureInfo(cultureName).DisplayName);
    }

    public async Task<IEnumerable<Permission>> GetPermissionsAsync()
    {
        var cultures = await _localizationService.GetSupportedCulturesAsync();

        return [ViewUITranslations, ManageUITranslations, .. cultures.Select(CreateCulturePermission)];
    }

    public IEnumerable<PermissionStereotype> GetDefaultStereotypes() =>
    [
        new PermissionStereotype
        {
            Name = OrchardCoreConstants.Roles.Administrator,
            Permissions = [ManageUITranslations],
        },
    ];
}
