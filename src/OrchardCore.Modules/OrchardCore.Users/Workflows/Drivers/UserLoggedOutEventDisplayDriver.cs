using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Users.Workflows.Activities;
using OrchardCore.Users.Workflows.ViewModels;
using OrchardCore.Workflows.Display;

namespace OrchardCore.Users.Workflows.Drivers;

public sealed class UserLoggedOutEventDisplayDriver : ActivityDisplayDriver<UserLoggedOutEvent, UserLoggedOutEventViewModel>
{
    public override Task<IDisplayResult> DisplayAsync(UserLoggedOutEvent activity, BuildDisplayContext context)
    {
        return CombineAsync(
            View("UserLoggedOutEvent_Fields_Thumbnail", new UserLoggedOutEventViewModel(activity)).Location("Thumbnail", "Content"),
            View("UserLoggedOutEvent_Fields_Design", new UserLoggedOutEventViewModel(activity)).Location("Design", "Content")
        );
    }
}
