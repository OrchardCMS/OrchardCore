using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Utilities;
using OrchardCore.DisplayManagement.ViewModels;

namespace OrchardCore.Users.Core.Services;

public sealed class UserDisplayNameShapeTableProvider : ShapeTableProvider
{
    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        builder.Describe("UserDisplayName")
            .OnDisplaying(context =>
            {
                var shape = context.Shape;
                var displayType = "UserDisplayName_" + (shape.DisplayType?.EncodeAlternateElement() ?? "Detail");

                // UserDisplayName_[DisplayType] e.g. UserDisplayName.SummaryAdmin.cshtml
                shape.AddAlternate(displayType);

                if (shape.GetModel<UserDisplayNameViewModel>()?.UserName is { Length: > 0 } userName)
                {
                    // UserDisplayName_[DisplayType]__[UserName] e.g. UserDisplayName-johndoe.SummaryAdmin.cshtml
                    shape.AddAlternate(displayType + "__" + userName.EncodeAlternateElement());
                }
            });

        return ValueTask.CompletedTask;
    }
}
