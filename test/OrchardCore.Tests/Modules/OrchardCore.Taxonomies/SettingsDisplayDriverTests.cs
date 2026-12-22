using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Implementation;
using OrchardCore.DisplayManagement.Theming;
using OrchardCore.Environment.Extensions;
using OrchardCore.Taxonomies.Drivers;
using OrchardCore.Taxonomies.Fields;
using OrchardCore.Taxonomies.Settings;
using OrchardCore.Tests.Modules.OrchardCore.ContentFields.Settings;
using OrchardCore.Tests.Stubs;

namespace OrchardCore.Tests.Modules.OrchardCore.Taxonomies;

public class SettingsDisplayDriverTests
{
    [Fact]
    public async Task TaxonomyFieldSettings_Default_Deserialize()
    {
        var settings = new TaxonomyFieldSettings
        {
            Hint = "Test Hint",
            Required = true,
            TaxonomyContentItemId = "TestContentId",
            Unique = true,
            LeavesOnly = true,
            Open = true,
        };

        var contentDefinition = DisplayDriverTestHelper.GetContentPartDefinition<TaxonomyField>(field => field.WithSettings(settings));

        var shapeResult = await DisplayDriverTestHelper.GetShapeResultAsync<TaxonomyFieldSettingsDriver>(contentDefinition);

        var shape = shapeResult.Shape.GetModel<TaxonomyFieldSettings>();

        Assert.Equal(settings.Hint, shape.Hint);
        Assert.Equal(settings.Required, shape.Required);
        Assert.Equal(settings.TaxonomyContentItemId, shape.TaxonomyContentItemId);
        Assert.Equal(settings.Unique, shape.Unique);
        Assert.Equal(settings.LeavesOnly, shape.LeavesOnly);
        Assert.Equal(settings.Open, shape.Open);
    }

    [Fact]
    public async Task TaxonomyFieldTagsEditorSettings_Default_Deserialize()
    {
        var settings = new TaxonomyFieldTagsEditorSettings
        {
            Open = true,
        };

        var contentDefinition = DisplayDriverTestHelper.GetContentPartDefinition<TaxonomyField>(field => field.WithSettings(settings));

        var shapeResult = await DisplayDriverTestHelper.GetShapeResultAsync<TaxonomyFieldTagsEditorSettingsDriver>(contentDefinition);

        var shape = shapeResult.Shape.GetModel<TaxonomyFieldTagsEditorSettings>();

        Assert.Equal(settings.Open, shape.Open);
    }
}
