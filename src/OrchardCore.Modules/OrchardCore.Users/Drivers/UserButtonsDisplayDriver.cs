using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Users.Models;

namespace OrchardCore.Users.Drivers;

public sealed class UserButtonsDisplayDriver : DisplayDriver<User>
{
    public override IDisplayResult Edit(User model, BuildEditorContext context)
    {
        return View("UserSaveButtons_Edit").Location("Actions");
    }
}
