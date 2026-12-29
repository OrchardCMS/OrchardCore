using System.Runtime.CompilerServices;
using OrchardCore.Layers;
using OrchardCore.Layers.Handlers;
using OrchardCore.Layers.Indexes;
using OrchardCore.Layers.Models;
using OrchardCore.Layers.Services;
using OrchardCore.Layers.ViewModels;

// These types moved to OrchardCore.Layers.Core so that modules can use the layers without the admin pages.
// Their namespaces are unchanged, so source consumers are unaffected; these forwarders preserve binary compatibility
// for code compiled against OrchardCore.Layers.
[assembly: TypeForwardedTo(typeof(Permissions))]
[assembly: TypeForwardedTo(typeof(LayerMetadataHandler))]
[assembly: TypeForwardedTo(typeof(LayerState))]
[assembly: TypeForwardedTo(typeof(LayerMetadataIndex))]
[assembly: TypeForwardedTo(typeof(LayerMetadataIndexProvider))]
[assembly: TypeForwardedTo(typeof(Layer))]
[assembly: TypeForwardedTo(typeof(LayerMetadata))]
[assembly: TypeForwardedTo(typeof(LayersDocument))]
[assembly: TypeForwardedTo(typeof(LayerSettings))]
[assembly: TypeForwardedTo(typeof(DefaultLayersMethodProvider))]
[assembly: TypeForwardedTo(typeof(ILayerService))]
[assembly: TypeForwardedTo(typeof(LayerFilter))]
[assembly: TypeForwardedTo(typeof(LayerService))]
[assembly: TypeForwardedTo(typeof(WidgetWrapper))]
