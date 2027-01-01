using Microsoft.Extensions.Localization;
using OrchardCore.ContentFields.Fields;
using OrchardCore.ContentFields.Settings;
using OrchardCore.ContentFields.ViewModels;
using OrchardCore.ContentManagement.Display.ContentDisplay;
using OrchardCore.ContentManagement.Display.Models;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Mvc.ModelBinding;

namespace OrchardCore.ContentFields.Drivers;

/// <summary>
/// Edits a <see cref="TextField"/> with the 'PhoneNumber' editor, which only accepts valid phone numbers
/// and stores them in E.164 format.
/// </summary>
public sealed class TextFieldPhoneNumberDisplayDriver : ContentFieldDisplayDriver<TextField>
{
    private readonly IPhoneFormatValidator _phoneFormatValidator;

    internal readonly IStringLocalizer S;

    public TextFieldPhoneNumberDisplayDriver(
        IPhoneFormatValidator phoneFormatValidator,
        IStringLocalizer<TextFieldPhoneNumberDisplayDriver> localizer)
    {
        _phoneFormatValidator = phoneFormatValidator;
        S = localizer;
    }

    public override IDisplayResult Edit(TextField field, BuildFieldEditorContext context)
    {
        return Initialize<EditTextFieldViewModel>(GetEditorShapeType(context), model =>
        {
            var settings = context.PartFieldDefinition.GetSettings<TextFieldSettings>();
            model.Text = context.IsNew && field.Text == null ? settings.DefaultValue : field.Text;
            model.Field = field;
            model.Part = context.ContentPart;
            model.PartFieldDefinition = context.PartFieldDefinition;
        });
    }

    public override async Task<IDisplayResult> UpdateAsync(TextField field, UpdateFieldEditorContext context)
    {
        await context.Updater.TryUpdateModelAsync(field, Prefix, f => f.Text);
        var settings = context.PartFieldDefinition.GetSettings<TextFieldSettings>();

        if (string.IsNullOrWhiteSpace(field.Text))
        {
            if (settings.Required)
            {
                context.Updater.ModelState.AddModelError(Prefix, nameof(field.Text), S["A value is required for {0}.", context.PartFieldDefinition.DisplayName()]);
            }

            return Edit(field, context);
        }

        // A generated value is computed after the update, so the submitted one isn't validated.
        if (settings.Type == FieldBehaviorType.Editable)
        {
            var result = _phoneFormatValidator.ValidateWithCurrentRegion(field.Text);

            if (result.Succeeded)
            {
                field.Text = result.Value.E164Number;
            }

            foreach (var error in result.Errors)
            {
                context.Updater.ModelState.AddModelError(Prefix, nameof(field.Text), error.Message);
            }
        }

        if (settings.MinLength.HasValue && field.Text.Length < settings.MinLength)
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(field.Text), S["{0} must be at least {1} characters long.", context.PartFieldDefinition.DisplayName(), settings.MinLength]);
        }

        if (settings.MaxLength.HasValue && field.Text.Length > settings.MaxLength)
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(field.Text), S["{0} can't be longer than {1} characters.", context.PartFieldDefinition.DisplayName(), settings.MaxLength]);
        }

        return Edit(field, context);
    }
}
