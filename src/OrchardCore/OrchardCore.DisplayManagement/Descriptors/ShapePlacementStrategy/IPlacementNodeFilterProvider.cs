namespace OrchardCore.DisplayManagement.Descriptors.ShapePlacementStrategy;

/// <summary>
/// Provides a filter of the placement rules, for instance <c>"contentType": [ "BlogPost" ]</c>.
/// </summary>
public interface IPlacementNodeFilterProvider
{
    /// <summary>
    /// The name of the property of the rule that has the expression of the filter.
    /// </summary>
    string Key { get; }

    /// <summary>
    /// Creates the filter of a rule, which returns whether a shape matches it.
    /// </summary>
    /// <remarks>
    /// This is called once per rule, so parse the expression here rather than in the filter. The filter is kept with the
    /// rule and used by all the requests, so it can't use a scoped service.
    /// </remarks>
    /// <param name="expression">
    /// The value of the property, usually read with <see cref="PlacementFilterExpression.GetValues"/>.
    /// </param>
    Func<ShapePlacementContext, bool> CreateFilter(object expression);
}
