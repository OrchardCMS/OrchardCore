using OrchardCore.DisplayManagement.Descriptors;

namespace OrchardCore.DisplayManagement;

/// <summary>
/// Provides templates that replace the ones of the modules and themes, for instance the ones stored in the database.
/// </summary>
public interface IShapeTemplateSource
{
    /// <summary>
    /// Returns the templates to use in the current scope, or <see langword="null"/> when there are none. It is called
    /// once, when the first shape of the scope is rendered.
    /// </summary>
    ValueTask<ShapeTemplates> GetTemplatesAsync();
}

/// <summary>
/// A set of templates, by shape type or alternate name.
/// </summary>
/// <remarks>
/// The templates resolved from a set are cached for as long as the instance is used, so return the same instance
/// until its templates change.
/// </remarks>
public sealed class ShapeTemplates
{
    /// <param name="templates">The templates by name, in a dictionary that isn't changed afterwards.</param>
    public ShapeTemplates(IReadOnlyDictionary<string, ShapeBinding> templates)
    {
        ArgumentNullException.ThrowIfNull(templates);

        Templates = templates;
    }

    /// <summary>
    /// The templates by shape type or alternate name.
    /// </summary>
    public IReadOnlyDictionary<string, ShapeBinding> Templates { get; }
}
