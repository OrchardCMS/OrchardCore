using OrchardCore.ContentManagement;
using OrchardCore.Layers.Models;
using OrchardCore.DisplayManagement;

namespace OrchardCore.Layers.ViewModels;

/// <summary>
/// The model of the <c>Widget_Wrapper</c> shape, which renders a widget of a layer.
/// </summary>
public class WidgetWrapper
{
    private LayerMetadata _layerMetadata;

    public ContentItem Widget { get; set; }
    public Shape Content { get; set; }

    /// <summary>
    /// Gets or sets the layer metadata of the widget. When it is not set by the code that renders the widget,
    /// it is read from the widget content item.
    /// </summary>
    public LayerMetadata LayerMetadata
    {
        get
        {
            if (_layerMetadata is null && Widget is not null)
            {
                Widget.TryGet(out _layerMetadata);
            }

            return _layerMetadata;
        }

        set => _layerMetadata = value;
    }
}
