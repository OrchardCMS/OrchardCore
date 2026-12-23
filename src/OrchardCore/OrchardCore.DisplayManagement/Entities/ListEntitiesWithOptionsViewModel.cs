using OrchardCore.DisplayManagement;

namespace OrchardCore.Infrastructure.Entities;

public class ListEntitiesWithOptionsViewModel<TOptions>
{
    public TOptions Options { get; set; }

    public Shape Pager { get; set; }
}
