namespace OrchardCore.Modules.Manifest;

/// <summary>
/// Declares a feature that provides an integration provider, such as an email, SMS or authentication service.
/// </summary>
/// <remarks>
/// <para>
/// An integration provider is a regular feature: it has an identifier, dependencies and startup classes, and it is
/// enabled and disabled through the features infrastructure. It differs from other features in how it is presented:
/// it is not listed on the Features page, and it is offered on the Integrations page instead, grouped by
/// <see cref="IntegrationType"/>, where users create and configure the integrations it provides.
/// </para>
/// <para>
/// The integrations page only lists a provider when a feature that exposes its <see cref="IntegrationType"/> is
/// enabled. The feature is enabled automatically the first time an integration is created from it.
/// </para>
/// </remarks>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true, Inherited = false)]
public class IntegrationProviderAttribute : FeatureAttribute
{
    private string _integrationType = "";

    /// <summary>
    /// Initializes a new instance of the <see cref="IntegrationProviderAttribute"/> class.
    /// </summary>
    public IntegrationProviderAttribute()
    {
    }

    /// <summary>
    /// Gets or sets the technical name of the type of integrations this provider offers, e.g. <c>Email</c> or <c>Sms</c>.
    /// </summary>
    /// <remarks>
    /// The type is exposed, with its display name and description, by the feature that consumes the integrations.
    /// </remarks>
    public virtual string IntegrationType
    {
        get => _integrationType;
        set => _integrationType = value?.Trim() ?? "";
    }

    /// <summary>
    /// Gets or sets the CSS classes of the icon shown for the provider, e.g. <c>fa-solid fa-envelope</c>.
    /// </summary>
    public virtual string Icon { get; set; } = "";
}
