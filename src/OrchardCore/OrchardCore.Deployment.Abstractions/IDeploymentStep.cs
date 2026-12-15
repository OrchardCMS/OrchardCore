using OrchardCore.Localization;

namespace OrchardCore.Deployment;

/// <summary>
/// Describes a <see cref="DeploymentStep"/>. Every step derives from <see cref="DeploymentStep"/> and implements it:
/// the static members are declared by the class of the step, so the steps can be listed and grouped without creating them,
/// and <c>services.AddDeployment&lt;TSource, TStep&gt;()</c> reads them when it registers the step.
/// </summary>
/// <remarks>
/// The static members are never persisted: they are read from the type of the step, and <see cref="Category"/> and
/// <see cref="Title"/> are translated at display time with <c>IStringLocalizerFactory.Localize</c>, using the type of
/// their source as the context.
/// </remarks>
public interface IDeploymentStep
{
    /// <summary>
    /// Gets or sets the identifier of the step in its deployment plan. <see cref="DeploymentStep"/> implements it.
    /// </summary>
    string Id { get; set; }

    /// <summary>
    /// Gets the name of the step, such as the name of the recipe step it exports.
    /// </summary>
    static abstract string Name { get; }

    /// <summary>
    /// Gets the category of the step, used to group the steps of the picker. Return a source of
    /// <see cref="CommonLocalizationSources"/>, such as <see cref="CommonLocalizationSources.ContentManagement"/>.
    /// </summary>
    static abstract LocalizationSource Category { get; }

    /// <summary>
    /// Gets the title of the step, shown as the heading of its screens. Declare it, alongside <see cref="Category"/>,
    /// with a source of the module's class of localization sources. It is <see langword="null"/> by default, in which case
    /// the heading is derived from the name of the type of the step.
    /// </summary>
    static virtual LocalizationSource Title => null;
}
