using Microsoft.Extensions.Localization;
using OrchardCore.Infrastructure;
using PhoneNumbers;

namespace OrchardCore;

public class PhoneFormatValidator : IPhoneFormatValidator
{
    internal readonly IStringLocalizer S;

    public PhoneFormatValidator(IStringLocalizer<PhoneFormatValidator> stringLocalizer)
    {
        S = stringLocalizer;
    }

    public Result<PhoneEntry> Validate(string phoneNumber, string defaultRegion = null)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            return Result.Failed<PhoneEntry>(S["Please provide a phone number."]);
        }

        var phoneNumberUtil = PhoneNumberUtil.GetInstance();

        PhoneNumber phone;
        try
        {
            phone = phoneNumberUtil.Parse(phoneNumber, defaultRegion);
        }
        catch (NumberParseException ex)
        {
            return Result.Failed<PhoneEntry>(ex.ErrorType switch
            {
                ErrorType.INVALID_COUNTRY_CODE => S["The phone number has a missing or invalid country code. For example, use +1 for the United States."],
                ErrorType.NOT_A_NUMBER => S["The value provided is not a valid phone number."],
                ErrorType.TOO_SHORT_AFTER_IDD => S["The phone number is too short after the country code."],
                ErrorType.TOO_SHORT_NSN => S["The phone number is too short."],
                ErrorType.TOO_LONG => S["The phone number is too long."],
                _ => S["Please provide a valid phone number."],
            });
        }

        var regionCode = phoneNumberUtil.GetRegionCodeForNumber(phone);

        if (!phoneNumberUtil.IsValidNumber(phone))
        {
            return Result.Failed<PhoneEntry>(regionCode is null
                ? S["Please provide a valid phone number."]
                : S["The phone number is not valid for the detected region ({0}).", regionCode]);
        }

        return Result.Success(new PhoneEntry
        {
            E164Number = phoneNumberUtil.Format(phone, PhoneNumberFormat.E164),
            NationalNumber = phoneNumberUtil.Format(phone, PhoneNumberFormat.NATIONAL),
            RegionCode = regionCode,
            CountryCode = phone.CountryCode,
        });
    }
}
