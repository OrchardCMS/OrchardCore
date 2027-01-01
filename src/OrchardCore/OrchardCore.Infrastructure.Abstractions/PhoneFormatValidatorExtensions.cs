using System.Globalization;
using OrchardCore.Infrastructure;

namespace OrchardCore;

public static class PhoneFormatValidatorExtensions
{
    /// <summary>
    /// Validates and parses a phone number typed by a user. A number without a country code is a number of the region
    /// of the current UI culture.
    /// </summary>
    /// <param name="validator">The <see cref="IPhoneFormatValidator"/>.</param>
    /// <param name="phoneNumber">The phone number to validate.</param>
    /// <returns>
    /// A <see cref="Result{PhoneEntry}"/> containing the parsed <see cref="PhoneEntry"/> on success,
    /// or one or more <see cref="ResultError"/> entries on failure.
    /// </returns>
    public static Result<PhoneEntry> ValidateWithCurrentRegion(this IPhoneFormatValidator validator, string phoneNumber)
    {
        ArgumentNullException.ThrowIfNull(validator);

        // A neutral culture, e.g. "fr", has no region, so use the one of its specific culture, e.g. "fr-FR".
        var culture = CultureInfo.CreateSpecificCulture(CultureInfo.CurrentUICulture.Name);

        var region = string.IsNullOrEmpty(culture.Name)
            ? null
            : new RegionInfo(culture.Name).TwoLetterISORegionName;

        return validator.Validate(phoneNumber, region);
    }
}
