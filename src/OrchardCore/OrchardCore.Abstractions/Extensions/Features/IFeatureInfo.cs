namespace OrchardCore.Environment.Extensions.Features;

public interface IFeatureInfo
{
    string Id { get; }
    string Name { get; }
    int Priority { get; }
    string Category { get; }
    string Description { get; }
    bool DefaultTenantOnly { get; }
    IExtensionInfo Extension { get; }
    string[] Before { get; }
    string[] After { get; }
    string[] Dependencies { get; }
    bool IsAlwaysEnabled { get; }
    bool EnabledByDependencyOnly { get; }

    /// <summary>
    /// Gets whether the feature is enabled automatically whenever all its <see cref="Dependencies"/> are enabled.
    /// </summary>
    /// <seealso cref="Modules.Manifest.FeatureAttribute.EnabledWithDependencies"/>
    bool EnabledWithDependencies => false;
}
