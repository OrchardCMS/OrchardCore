using OrchardCore.ContentManagement.Display.ContentDisplay;
using OrchardCore.ContentManagement.Display.Models;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Menu.Models;
using OrchardCore.Menu.ViewModels;

namespace OrchardCore.Menu.Drivers;

public sealed class ContentMenuItemPartDisplayDriver : ContentPartDisplayDriver<ContentMenuItemPart>
{
    public override IDisplayResult Display(ContentMenuItemPart part, BuildPartDisplayContext context)
    {
        return Combine(
            View("ContentMenuItemPart_Admin", part)
            .Location("Admin", "Content:10"),
            View("ContentMenuItemPart_Thumbnail", part)
            .Location("Thumbnail", "Content:10")
        );
    }

    public override IDisplayResult Edit(ContentMenuItemPart part, BuildPartEditorContext context)
    {
        return Initialize<ContentMenuItemPartEditViewModel>("ContentMenuItemPart_Edit", model =>
        {
            model.Name = part.ContentItem.DisplayText;
            model.CheckContentPermissions = part.CheckContentPermissions;
            model.MenuItemPart = part;
        });
    }

    public override async Task<IDisplayResult> UpdateAsync(ContentMenuItemPart part, UpdatePartEditorContext context)
    {
        var model = new ContentMenuItemPartEditViewModel();

        await context.Updater.TryUpdateModelAsync(model, Prefix);

        part.ContentItem.DisplayText = model.Name;
        part.CheckContentPermissions = model.CheckContentPermissions;

        return Edit(part, context);
    }
}
