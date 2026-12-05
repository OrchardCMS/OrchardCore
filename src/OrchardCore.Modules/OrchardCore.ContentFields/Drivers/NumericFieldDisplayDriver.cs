using System.Globalization;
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

public sealed class NumericFieldDisplayDriver : ContentFieldDisplayDriver<NumericField>
{
    // No group separators: with NumberStyles.Any, the other convention's decimal separator was read as a group separator,
    // so "152.52" became 15252 in a culture that writes a decimal comma, and "13,5" became 135 in one that writes a point.
    private const NumberStyles ValueStyles = NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite
        | NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;

    private static readonly NumberFormatInfo _commaDecimal = NumberFormatInfo.ReadOnly(new NumberFormatInfo
    {
        NumberDecimalSeparator = ",",
        NumberGroupSeparator = ".",
    });

    internal readonly IStringLocalizer S;

    public NumericFieldDisplayDriver(IStringLocalizer<NumericFieldDisplayDriver> localizer)
    {
        S = localizer;
    }

    /// <summary>
    /// Parses a typed value with the culture's decimal separator, then with a decimal point, then with a decimal comma.
    /// Group separators are not accepted, so a value is never silently read as a different number. The decimals are kept
    /// as typed ("1.500" has three), for the field's scale check.
    /// </summary>
    public static bool TryParseValue(string text, CultureInfo culture, out decimal value)
        => decimal.TryParse(text, ValueStyles, culture, out value)
        || decimal.TryParse(text, ValueStyles, CultureInfo.InvariantCulture, out value)
        || decimal.TryParse(text, ValueStyles, _commaDecimal, out value);

    /// <summary>
    /// Formats a stored value for the editor, without trailing zeros beyond the field's scale (12.5000 is shown as 12.50 in a
    /// two-decimal field), so that saving the form unchanged passes the scale check.
    /// </summary>
    public static string FormatValue(decimal value, int scale, CultureInfo culture)
    {
        var trimmed = Math.Round(value, Math.Clamp(scale, 0, 28));

        return Convert.ToString(trimmed == value ? trimmed : value, culture);
    }

    public override IDisplayResult Display(NumericField field, BuildFieldDisplayContext context)
    {
        return Initialize<DisplayNumericFieldViewModel>(GetDisplayShapeType(context), model =>
        {
            model.Field = field;
            model.Part = context.ContentPart;
            model.PartFieldDefinition = context.PartFieldDefinition;
        })
        .Location(OrchardCoreConstants.DisplayType.Detail, "Content")
        .Location(OrchardCoreConstants.DisplayType.Summary, "Content");
    }

    public override IDisplayResult Edit(NumericField field, BuildFieldEditorContext context)
    {
        return Initialize<EditNumericFieldViewModel>(GetEditorShapeType(context), model =>
        {
            var settings = context.PartFieldDefinition.GetSettings<NumericFieldSettings>();

            // The default value of a field is intended for the editor when a new content item
            // is created (not for APIs). Since we may want to render the editor of a content
            // item that was created by code, we only set the default value in the <input>
            // of the field if it doesn't already have a value.

            if (field.Value.HasValue)
            {
                model.Value = FormatValue(field.Value.Value, settings.Scale, CultureInfo.CurrentUICulture);
            }
            else if (context.IsNew)
            {
                // The content item is new and the field is not initialized, we can 
                // use the default value from the settings in the editor.
                model.Value = settings.DefaultValue;
            }

            model.Field = field;
            model.Part = context.ContentPart;
            model.PartFieldDefinition = context.PartFieldDefinition;
        });
    }

    public override async Task<IDisplayResult> UpdateAsync(NumericField field, UpdateFieldEditorContext context)
    {
        var viewModel = new EditNumericFieldViewModel();

        await context.Updater.TryUpdateModelAsync(viewModel, Prefix, f => f.Value);
        var settings = context.PartFieldDefinition.GetSettings<NumericFieldSettings>();

        field.Value = null;

        if (string.IsNullOrWhiteSpace(viewModel.Value))
        {
            if (settings.Required)
            {
                context.Updater.ModelState.AddModelError(Prefix, nameof(field.Value), S["A value is required for {0}.", context.PartFieldDefinition.DisplayName()]);
            }
        }
        else if (!TryParseValue(viewModel.Value, CultureInfo.CurrentUICulture, out var value))
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(field.Value), S["{0} is an invalid number.", context.PartFieldDefinition.DisplayName()]);
        }
        else
        {
            field.Value = value;

            if (settings.Minimum.HasValue && value < settings.Minimum.Value)
            {
                context.Updater.ModelState.AddModelError(Prefix, nameof(field.Value), S["The value must be greater than {0}.", settings.Minimum.Value]);
            }

            if (settings.Maximum.HasValue && value > settings.Maximum.Value)
            {
                context.Updater.ModelState.AddModelError(Prefix, nameof(field.Value), S["The value must be less than {0}.", settings.Maximum.Value]);
            }

            // Check the number of decimals as typed: "1.500" in a two-decimal field is rejected rather than read as 1.5,
            // since in a culture that groups with a point it means one thousand five hundred.
            if (value.Scale > settings.Scale)
            {
                if (settings.Scale == 0)
                {
                    context.Updater.ModelState.AddModelError(Prefix, nameof(field.Value), S["The {0} field must be an integer.", context.PartFieldDefinition.DisplayName()]);
                }
                else
                {
                    context.Updater.ModelState.AddModelError(Prefix, nameof(field.Value), S["Invalid number of digits for {0}, max allowed: {1}.", context.PartFieldDefinition.DisplayName(), settings.Scale]);
                }
            }
        }

        return Edit(field, context);
    }
}
