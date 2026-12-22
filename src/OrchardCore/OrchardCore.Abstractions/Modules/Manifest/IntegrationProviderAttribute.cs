namespace OrchardCore.Modules.Manifest;

/// <summary>
/// Declares a feature that provides an integration provider, such as an email, SMS or authentication service.
/// </summary>
/// <remarks>
/// <para>
/// An integration provider is a regular feature: it has an identifier, dependencies and startup classes, and it is
/// enabled and disabled through the features infrastructure. It differs from other features in how it is presented:
/// it is not listed on the Features page, and it is offered on the Integrations page instead, under each of its
/// <see cref="IntegrationTypes"/>, where users create and configure the integrations it provides.
/// </para>
/// <para>
/// The integrations page only lists a provider when a feature that exposes one of its <see cref="IntegrationTypes"/>
/// is enabled. The feature is enabled automatically the first time an integration is saved from it, so it only holds
/// the services that send or use the integrations at run time. The editor of its integrations is registered by
/// another feature of the same module, declared with <see cref="FeatureAttribute.EnabledWithDependencies"/> and
/// depending on the Integrations feature and on the features exposing its types, so the editor is available before
/// the provider is enabled.
/// </para>
/// <para>
/// A provider has a single integration unless it sets <see cref="AllowMultipleInstances"/>.
/// </para>
/// </remarks>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true, Inherited = false)]
public class IntegrationProviderAttribute : FeatureAttribute
{
    private string[] _integrationTypes = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="IntegrationProviderAttribute"/> class.
    /// </summary>
    public IntegrationProviderAttribute()
    {
    }

    /// <summary>
    /// Gets or sets the technical names of the types of integrations this provider offers, e.g. <c>Email</c> and
    /// <c>Sms</c> for a service sending both. Each integration of the provider is an integration of every one of them.
    /// </summary>
    /// <remarks>
    /// A type is exposed, with its display name and description, by the feature that consumes the integrations.
    /// </remarks>
    public virtual string[] IntegrationTypes
    {
        get => _integrationTypes;
        set => _integrationTypes = value?
            .Where(type => !string.IsNullOrWhiteSpace(type))
            .Select(type => type.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray() ?? [];
    }

    /// <summary>
    /// Gets or sets the CSS classes of the icon shown for the provider, e.g. <c>fa-solid fa-envelope</c>.
    /// </summary>
    public virtual string Icon { get; set; } = "";

    /// <summary>
    /// Gets or sets whether the provider can have several integrations, such as several SMTP servers. By default, a
    /// provider has a single integration, created from the admin, a recipe or the configuration of the tenant.
    /// </summary>
    public virtual bool AllowMultipleInstances { get; set; }
}
