using OrchardCore.ContentFields.Fields;
using OrchardCore.ContentFields.Settings;
using OrchardCore.ContentFields.Settings.Models;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Implementation;
using OrchardCore.DisplayManagement.Theming;
using OrchardCore.Environment.Extensions;
using OrchardCore.Liquid;
using OrchardCore.Localization;
using OrchardCore.Tests.Stubs;

namespace OrchardCore.Tests.Modules.OrchardCore.ContentFields.Settings;

public class SettingsDisplayDriverTests
{
    [Fact]
    public async Task BooleanFieldSettings_Default_Deserialize()
    {
        var settings = new BooleanFieldSettings
        {
            DefaultValue = true,
            Hint = "Test Hint",
            Label = "Test Label",
        };

        var contentDefinition = DisplayDriverTestHelper.GetContentPartDefinition<BooleanField>(field => field.WithSettings(settings));

        var shapeResult = await DisplayDriverTestHelper.GetShapeResultAsync<BooleanFieldSettingsDriver>(contentDefinition);

        var shape = shapeResult.Shape.GetModel<BooleanFieldSettings>();

        Assert.Equal(settings.Hint, shape.Hint);
        Assert.Equal(settings.Label, shape.Label);
        Assert.Equal(settings.DefaultValue, shape.DefaultValue);
    }

    [Fact]
    public async Task DateFieldSettings_Default_Deserialize()
    {
        var settings = new DateFieldSettings
        {
            Hint = "Test Hint",
            Required = true,
        };

        var contentDefinition = DisplayDriverTestHelper.GetContentPartDefinition<DateField>(field => field.WithSettings(settings));

        var shapeResult = await DisplayDriverTestHelper.GetShapeResultAsync<DateFieldSettingsDriver>(contentDefinition);

        var shape = shapeResult.Shape.GetModel<DateFieldSettings>();

        Assert.Equal(settings.Hint, shape.Hint);
        Assert.Equal(settings.Required, shape.Required);
    }

    [Fact]
    public async Task DateTimeFieldSettings_Default_Deserialize()
    {
        var settings = new DateTimeFieldSettings
        {
            Hint = "Test Hint",
            Required = true,
        };

        var contentDefinition = DisplayDriverTestHelper.GetContentPartDefinition<DateTimeField>(field => field.WithSettings(settings));

        var shapeResult = await DisplayDriverTestHelper.GetShapeResultAsync<DateTimeFieldSettingsDriver>(contentDefinition);

        var shape = shapeResult.Shape.GetModel<DateTimeFieldSettings>();

        Assert.Equal(settings.Hint, shape.Hint);
        Assert.Equal(settings.Required, shape.Required);
    }

    [Fact]
    public async Task LinkFieldSettings_Default_Deserialize()
    {
        var settings = new LinkFieldSettings
        {
            Hint = "Test Hint",
            HintLinkText = "Test Hint Link Text",
            Required = true,
            LinkTextMode = LinkTextMode.Static,
            UrlPlaceholder = "Test Url Placeholder",
            TextPlaceholder = "Test Text Placeholder",
            DefaultUrl = "https://www.orchardcore.net",
            DefaultText = "Test Text",
            DefaultTarget = "Test Target",
        };

        var contentDefinition = DisplayDriverTestHelper.GetContentPartDefinition<LinkField>(field => field.WithSettings(settings));

        var shapeResult = await DisplayDriverTestHelper.GetShapeResultAsync<LinkFieldSettingsDriver>(contentDefinition);

        var shape = shapeResult.Shape.GetModel<LinkFieldSettings>();

        Assert.Equal(settings.Hint, shape.Hint);
        Assert.Equal(settings.HintLinkText, shape.HintLinkText);
        Assert.Equal(settings.Required, shape.Required);
        Assert.Equal(settings.LinkTextMode, shape.LinkTextMode);
        Assert.Equal(settings.UrlPlaceholder, shape.UrlPlaceholder);
        Assert.Equal(settings.TextPlaceholder, shape.TextPlaceholder);
        Assert.Equal(settings.DefaultUrl, shape.DefaultUrl);
        Assert.Equal(settings.DefaultText, shape.DefaultText);
        Assert.Equal(settings.DefaultTarget, shape.DefaultTarget);
    }

    [Fact]
    public async Task LocalizationSetContentPickerFieldSettings_Default_Deserialize()
    {
        var settings = new LocalizationSetContentPickerFieldSettings
        {
            Hint = "Test Hint",
            Required = true,
            Multiple = true,
            DisplayedContentTypes = ["one", "two", "three"],
        };

        var contentDefinition = DisplayDriverTestHelper.GetContentPartDefinition<LocalizationSetContentPickerField>(field => field.WithSettings(settings));

        var shapeResult = await DisplayDriverTestHelper.GetShapeResultAsync<LocalizationSetContentPickerFieldSettingsDriver>(contentDefinition);

        var shape = shapeResult.Shape.GetModel<LocalizationSetContentPickerFieldSettings>();

        Assert.Equal(settings.Hint, shape.Hint);
        Assert.Equal(settings.Required, shape.Required);
        Assert.Equal(settings.Multiple, shape.Multiple);
        Assert.Equal(settings.DisplayedContentTypes, shape.DisplayedContentTypes);
    }

    [Fact]
    public async Task NumericFieldSettings_Default_Deserialize()
    {
        var settings = new NumericFieldSettings
        {
            Hint = "Test Hint",
            Required = true,
            Scale = 4,
            Minimum = 3,
            Maximum = 1000,
            Placeholder = "Test Placeholder",
            DefaultValue = "Test Default Value",
        };

        var contentDefinition = DisplayDriverTestHelper.GetContentPartDefinition<NumericField>(field => field.WithSettings(settings));

        var shapeResult = await DisplayDriverTestHelper.GetShapeResultAsync<NumericFieldSettingsDriver>(contentDefinition);

        var shape = shapeResult.Shape.GetModel<NumericFieldSettings>();

        Assert.Equal(settings.Hint, shape.Hint);
        Assert.Equal(settings.Required, shape.Required);
        Assert.Equal(settings.Scale, shape.Scale);
        Assert.Equal(settings.Minimum, shape.Minimum);
        Assert.Equal(settings.Maximum, shape.Maximum);
        Assert.Equal(settings.Placeholder, shape.Placeholder);
        Assert.Equal(settings.DefaultValue, shape.DefaultValue);
    }

    [Fact]
    public async Task TextFieldSettings_Default_Deserialize()
    {
        var settings = new TextFieldSettings
        {
            DefaultValue = "Test Default",
            Hint = "Test Hint",
            Required = true,
            MinLength = 2,
            MaxLength = 100,
        };

        var contentDefinition = DisplayDriverTestHelper.GetContentPartDefinition<TextField>(field => field.WithSettings(settings));

        var liquidTemplateManagerMock = new Mock<ILiquidTemplateManager>();

        liquidTemplateManagerMock.Setup(m => m.Validate(It.IsAny<string>(), out It.Ref<IEnumerable<string>>.IsAny))
            .Returns(true)
            .Callback((string template, out IEnumerable<string> errors) =>
            {
                errors = new List<string>(); // set to empty errors
            });

        var shapeResult = await DisplayDriverTestHelper.GetShapeResultAsync(
            new TextFieldSettingsDriver(liquidTemplateManagerMock.Object, new StringLocalizer<TextFieldSettingsDriver>(new NullStringLocalizerFactory())),
            contentDefinition);

        var stringLocalizer = new StringLocalizer<TextFieldSettingsDriver>(new NullStringLocalizerFactory());

        var shape = shapeResult.Shape.GetModel<TextFieldSettingsViewModel>();

        Assert.Equal(settings.Hint, shape.Hint);
        Assert.Equal(settings.DefaultValue, shape.DefaultValue);
        Assert.Equal(settings.Required, shape.Required);
        Assert.Equal(settings.MinLength, shape.MinLength);
        Assert.Equal(settings.MaxLength, shape.MaxLength);
    }

    [Fact]
    public async Task TimeFieldSettings_Default_Deserialize()
    {
        var settings = new TimeFieldSettings
        {
            Hint = "Test Hint",
            Required = true,
            Step = "Test Step",
        };

        var contentDefinition = DisplayDriverTestHelper.GetContentPartDefinition<TimeField>(field => field.WithSettings(settings));

        var shapeResult = await DisplayDriverTestHelper.GetShapeResultAsync<TimeFieldSettingsDriver>(contentDefinition);

        var shape = shapeResult.Shape.GetModel<TimeFieldSettings>();

        Assert.Equal(settings.Hint, shape.Hint);
        Assert.Equal(settings.Required, shape.Required);
        Assert.Equal(settings.Step, shape.Step);
    }

    [Fact]
    public async Task YouTubeFieldSettings_Default_Deserialize()
    {
        var settings = new YoutubeFieldSettings
        {
            Hint = "Test Hint",
            Label = "Test Label",
            Width = 1024,
            Height = 768,
            Required = true,
        };

        var contentDefinition = DisplayDriverTestHelper.GetContentPartDefinition<YoutubeField>(field => field.WithSettings(settings));

        var shapeResult = await DisplayDriverTestHelper.GetShapeResultAsync<YoutubeFieldSettingsDriver>(contentDefinition);

        var shape = shapeResult.Shape.GetModel<YoutubeFieldSettings>();

        Assert.Equal(settings.Hint, shape.Hint);
        Assert.Equal(settings.Label, shape.Label);
        Assert.Equal(settings.Width, shape.Width);
        Assert.Equal(settings.Height, shape.Height);
        Assert.Equal(settings.Required, shape.Required);
    }
}
