using OrchardCore.Data;
using OrchardCore.Data.Documents;

namespace OrchardCore.Layers.Models;

[StoredTypeName("OrchardCore.Layers.Models.LayersDocument, OrchardCore.Layers")]
public class LayersDocument : Document
{
    public List<Layer> Layers { get; set; } = [];
}
