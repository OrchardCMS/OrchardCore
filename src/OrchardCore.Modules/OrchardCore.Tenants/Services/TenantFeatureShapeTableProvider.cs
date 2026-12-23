using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.Modules;
using OrchardCore.Tenants.ViewModels;

namespace OrchardCore.Tenants.Services;

[RequireFeatures("OrchardCore.Features")]
public class TenantFeatureShapeTableProvider : ShapeTableProvider
{
    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        builder.Describe("TenantActionButtons")
               .OnDisplaying(context =>
               {
                   if (context.Shape.Model is ShellSettingsEntry entry)
                   {
                       context.Shape.Add(new Shape("ManageFeaturesActionButton", entry), "10");
                   }
               });

        return ValueTask.CompletedTask;
    }
}
