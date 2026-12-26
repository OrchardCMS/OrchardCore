using System.Linq.Expressions;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.ContentFields.Drivers;
using OrchardCore.ContentFields.Fields;
using OrchardCore.ContentFields.Settings;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display.ContentDisplay;
using OrchardCore.ContentManagement.Display.Models;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.Localization;
using ContentFieldsStartup = OrchardCore.ContentFields.Startup;

namespace OrchardCore.Tests.Modules.OrchardCore.ContentFields.Drivers;

public class TextFieldPhoneNumberDisplayDriverTests
{
    [Theory]
    [InlineData("+1 (415) 555-2671", "+14155552671", true)]
    [InlineData("+1", "+1", false)]
    [InlineData(null, null, true)]
    public async Task UpdateAsync_EditableField_ValidatesPhoneNumber(string postedText, string expectedText, bool isValid)
    {
        var (text, modelState) = await UpdateAsync(postedText, new TextFieldSettings());

        Assert.Equal(expectedText, text);
        Assert.Equal(isValid, modelState.IsValid);
    }

    [Fact]
    public async Task UpdateAsync_GeneratedField_KeepsText()
    {
        var (text, modelState) = await UpdateAsync("+1", new TextFieldSettings { Type = FieldBehaviorType.GeneratedDisabled });

        Assert.Equal("+1", text);
        Assert.True(modelState.IsValid);
    }

    [Fact]
    public async Task UpdateAsync_RequiredFieldWithoutText_Fails()
    {
        var (_, modelState) = await UpdateAsync(" ", new TextFieldSettings { Required = true });

        Assert.Equal(1, modelState.ErrorCount);
    }

    [Theory]
    [InlineData(null, 11, false)]
    [InlineData(null, 12, true)]
    [InlineData(13, null, false)]
    [InlineData(12, null, true)]
    public async Task UpdateAsync_LengthLimit_AppliesToStoredNumber(int? minLength, int? maxLength, bool isValid)
    {
        var (_, modelState) = await UpdateAsync("+1 (415) 555-2671", new TextFieldSettings { MinLength = minLength, MaxLength = maxLength });

        Assert.Equal(isValid, modelState.IsValid);
    }

    [Theory]
    [InlineData("PhoneNumber", typeof(TextFieldPhoneNumberDisplayDriver))]
    [InlineData("Tel", typeof(TextFieldDisplayDriver))]
    [InlineData("", typeof(TextFieldDisplayDriver))]
    [InlineData(null, typeof(TextFieldDisplayDriver))]
    public void ConfigureServices_TextFieldEditor_UsesSingleDriver(string editor, Type expectedDriver)
    {
        var services = new ServiceCollection();
        new ContentFieldsStartup().ConfigureServices(services);

        var options = services.BuildServiceProvider().GetRequiredService<IOptions<ContentDisplayOptions>>().Value;
        var drivers = options.ContentFieldOptions[nameof(TextField)].EditorDrivers.Where(driver => driver.Editor(editor));

        Assert.Equal(expectedDriver, Assert.Single(drivers).DisplayDriverType);
    }

    private static async Task<(string Text, ModelStateDictionary ModelState)> UpdateAsync(string postedText, TextFieldSettings settings)
    {
        var modelState = new ModelStateDictionary();
        var updater = new Mock<IUpdateModel>();
        updater.SetupGet(u => u.ModelState).Returns(modelState);
        updater.Setup(u => u.TryUpdateModelAsync(It.IsAny<TextField>(), It.IsAny<string>(), It.IsAny<Expression<Func<TextField, object>>[]>()))
            .Callback((TextField field, string _, Expression<Func<TextField, object>>[] _) => field.Text = postedText)
            .ReturnsAsync(true);

        var driver = new TextFieldPhoneNumberDisplayDriver(
            new PhoneFormatValidator(new StringLocalizer<PhoneFormatValidator>(new NullStringLocalizerFactory())),
            new StringLocalizer<TextFieldPhoneNumberDisplayDriver>(new NullStringLocalizerFactory()));

        var fieldDefinition = new ContentPartFieldDefinition(new ContentFieldDefinition(nameof(TextField)), "Phone", new JsonObject
        {
            [nameof(ContentPartFieldSettings)] = JObject.FromObject(new ContentPartFieldSettings { Editor = "PhoneNumber" }),
            [nameof(TextFieldSettings)] = JObject.FromObject(settings),
        });

        var context = new UpdateFieldEditorContext(
            new ContentPart(),
            typePartDefinition: null,
            fieldDefinition,
            new UpdateEditorContext(model: null, groupId: string.Empty, isNew: false, htmlFieldPrefix: string.Empty, shapeFactory: null, layout: null, updater.Object));

        var textField = new TextField();

        await driver.UpdateAsync(textField, context);

        return (textField.Text, modelState);
    }
}
