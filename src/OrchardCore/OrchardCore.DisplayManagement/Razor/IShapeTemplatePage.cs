using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace OrchardCore.DisplayManagement.Razor;

/// <summary>
/// A Razor page that can be the template of a shape.
/// </summary>
internal interface IShapeTemplatePage
{
    /// <summary>
    /// Sets the shape to render.
    /// </summary>
    /// <param name="context">The rendering of the shape.</param>
    /// <param name="viewData">
    /// The view data of the page when it already rendered a shape, or <see langword="null"/> to create it.
    /// </param>
    /// <param name="parentViewData">The view data of the view or template that renders the shape.</param>
    /// <returns>The view data of the page, that holds the model of the shape.</returns>
    ViewDataDictionary SetShape(ShapeRenderContext context, ViewDataDictionary viewData, ViewDataDictionary parentViewData);
}
