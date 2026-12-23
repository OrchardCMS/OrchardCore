using OrchardCore.Localization;

namespace OrchardCore.Tenants;

/// <summary>
/// Untranslated strings of this module. Their PO context is <c>OrchardCore.Tenants.TenantsLocalizationSources</c>.
/// </summary>
/// <remarks>
/// Use the sources of <see cref="CommonLocalizationSources"/> for the strings that have the same meaning across modules.
/// </remarks>
internal static class TenantsLocalizationSources
{
    /// <summary>The "Disabled" outcome of an activity that disabled a tenant, not a current-state badge.</summary>
    public static readonly LocalizationSource TenantDisabledOutcome = LocalizationSource.Create("Disabled", typeof(TenantsLocalizationSources),
        note: "Workflow outcome indicating that the activity disabled a tenant; not a current-state badge.");

    /// <summary>The "Enabled" outcome of an activity that enabled a tenant, not a current-state badge.</summary>
    public static readonly LocalizationSource TenantEnabledOutcome = LocalizationSource.Create("Enabled", typeof(TenantsLocalizationSources),
        note: "Workflow outcome indicating that the activity enabled a tenant; not a current-state badge.");

    /// <summary>Gets the "Tenant" activity category.</summary>
    public static readonly LocalizationSource Tenant = LocalizationSource.Create("Tenant", typeof(TenantsLocalizationSources));

    /// <summary>The "URL" card name.</summary>
    public static readonly LocalizationSource Url = LocalizationSource.Create("URL", typeof(TenantsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Setup presets" card name.</summary>
    public static readonly LocalizationSource SetupPresets = LocalizationSource.Create("Setup presets", typeof(TenantsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Features" card name.</summary>
    public static readonly LocalizationSource Features = LocalizationSource.Create("Features", typeof(TenantsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Administrator" card name.</summary>
    public static readonly LocalizationSource Administrator = LocalizationSource.Create("Administrator", typeof(TenantsLocalizationSources),
        note: "Card name.");

    /// <summary>The "Database" card name.</summary>
    public static readonly LocalizationSource Database = LocalizationSource.Create("Database", typeof(TenantsLocalizationSources),
        note: "Card name.");
}
