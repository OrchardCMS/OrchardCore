using OrchardCore.Admin;
using OrchardCore.ContentManagement.Display;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.Lists.Models;

namespace OrchardCore.Lists.Services;

public sealed class ListPartAdminListDisplayManager : IAdminListItemDisplayManager<ListPartAdminListEntry>
{
    private readonly IContentItemDisplayManager _displayManager;

    public ListPartAdminListDisplayManager(IContentItemDisplayManager displayManager)
    {
        _displayManager = displayManager;
    }

    public async Task<Shape> BuildDisplayAsync(ListPartAdminListEntry model, IUpdateModel updater, string displayType)
    {
        var row = await _displayManager.BuildDisplayAsync(model.ContentItem, model.Updater ?? updater, displayType, model.GroupId);
        row.RemoveZone("Checkbox");
        row.RemoveZone("Select");

        if (model.EnableOrdering)
        {
            row.GetOrAddZone("Selectors").Add(new Shape("ListPart_Sortable"));
        }

        return row;
    }
}
