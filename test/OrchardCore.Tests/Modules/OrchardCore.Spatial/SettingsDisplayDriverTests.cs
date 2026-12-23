using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Implementation;
using OrchardCore.DisplayManagement.Theming;
using OrchardCore.Environment.Extensions;
using OrchardCore.Spatial.Drivers;
using OrchardCore.Spatial.Fields;
using OrchardCore.Spatial.Settings;
using OrchardCore.Tests.Modules.OrchardCore.ContentFields.Settings;
using OrchardCore.Tests.Stubs;

namespace OrchardCore.Tests.Modules.OrchardCore.Spatial;

public class SettingsDisplayDriverTests
{
    [Fact]
    public async Task GeoPointFieldSettings_Default_Deserialize()
    {
        var settings = new GeoPointFieldSettings
        {
            Hint = "Test Hint",
            Required = true,
        };

        var contentDefinition = DisplayDriverTestHelper.GetContentPartDefinition<GeoPointField>(field => field.WithSettings(settings));

        var shapeResult = await DisplayDriverTestHelper.GetShapeResultAsync<GeoPointFieldSettingsDriver>(contentDefinition);

        var shape = shapeResult.Shape.GetModel<GeoPointFieldSettings>();

        Assert.Equal(settings.Hint, shape.Hint);
        Assert.Equal(settings.Required, shape.Required);
    }
}
