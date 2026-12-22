using System.Linq.Expressions;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.ContentFields.Drivers;
using OrchardCore.ContentFields.Fields;
using OrchardCore.ContentFields.Settings;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display.Models;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.Localization;

namespace OrchardCore.Tests.Modules.OrchardCore.ContentFields.Drivers;

public class TextFieldDisplayDriverTests
{
    [Theory]
    [InlineData("PhoneNumber", FieldBehaviorType.Editable, "+1 (415) 555-2671", "+14155552671", true)]
    [InlineData("PhoneNumber", FieldBehaviorType.Editable, "+1", "+1", false)]
    [InlineData("PhoneNumber", FieldBehaviorType.Editable, null, null, true)]
    [InlineData("PhoneNumber", FieldBehaviorType.GeneratedDisabled, "+1", "+1", true)]
    [InlineData("Tel", FieldBehaviorType.Editable, "+1 (415) 555-2671", "+1 (415) 555-2671", true)]
    [InlineData("Tel", FieldBehaviorType.Editable, "+1", "+1", true)]
    public async Task UpdateAsync_PhoneEditor_ValidatesPhoneNumber(string editor, FieldBehaviorType type, string postedText, string expectedText, bool isValid)
    {
        var modelState = new ModelStateDictionary();
        var updater = new Mock<IUpdateModel>();
        updater.SetupGet(u => u.ModelState).Returns(modelState);
        updater.Setup(u => u.TryUpdateModelAsync(It.IsAny<TextField>(), It.IsAny<string>(), It.IsAny<Expression<Func<TextField, object>>[]>()))
            .Callback((TextField field, string _, Expression<Func<TextField, object>>[] _) => field.Text = postedText)
            .ReturnsAsync(true);

        var driver = new TextFieldDisplayDriver(
            new PhoneFormatValidator(new StringLocalizer<PhoneFormatValidator>(new NullStringLocalizerFactory())),
            new StringLocalizer<TextFieldDisplayDriver>(new NullStringLocalizerFactory()));

        var fieldDefinition = new ContentPartFieldDefinition(new ContentFieldDefinition(nameof(TextField)), "Phone", new JsonObject
        {
            [nameof(ContentPartFieldSettings)] = JObject.FromObject(new ContentPartFieldSettings { Editor = editor }),
            [nameof(TextFieldSettings)] = JObject.FromObject(new TextFieldSettings { Type = type }),
        });

        var context = new UpdateFieldEditorContext(
            new ContentPart(),
            typePartDefinition: null,
            fieldDefinition,
            new UpdateEditorContext(model: null, groupId: string.Empty, isNew: false, htmlFieldPrefix: string.Empty, shapeFactory: null, zoneHolding: null, updater.Object));

        var textField = new TextField();

        await driver.UpdateAsync(textField, context);

        Assert.Equal(expectedText, textField.Text);
        Assert.Equal(isValid, modelState.IsValid);
    }
}
