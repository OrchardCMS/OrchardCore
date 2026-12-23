using OrchardCore.DisplayManagement;

namespace OrchardCore.Infrastructure.Entities;

public class ModelEntry<T>
{
    public T Model { get; set; }

    public Shape Shape { get; set; }
}
