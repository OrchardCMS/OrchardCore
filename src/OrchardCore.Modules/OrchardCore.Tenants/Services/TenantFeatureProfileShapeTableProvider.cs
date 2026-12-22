using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.Tenants.ViewModels;

namespace OrchardCore.Tenants.Services;

public class TenantFeatureProfileShapeTableProvider : ShapeTableProvider
{
    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        builder.Describe("TenantActionTags")
               .OnDisplaying(context =>
               {
                   if (context.Shape.Model is ShellSettingsEntry entry)
                   {
                       context.Shape.Add(new Shape("ProfileFeatureTags", entry), "10");
                   }
               });

        return ValueTask.CompletedTask;
    }
}
