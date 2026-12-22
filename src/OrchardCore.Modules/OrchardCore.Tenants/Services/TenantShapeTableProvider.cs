using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.Tenants.ViewModels;

namespace OrchardCore.Tenants.Services;

public class TenantShapeTableProvider : ShapeTableProvider
{
    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        builder.Describe("TenantActionButtons")
            .OnDisplaying(context =>
            {
                if (context.Shape.Model is ShellSettingsEntry entry)
                {
                    context.Shape.Add(new Shape("ManageTenantActionButtons", entry), "5");
                }
            });

        return ValueTask.CompletedTask;
    }
}
