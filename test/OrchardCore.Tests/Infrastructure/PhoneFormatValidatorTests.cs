using OrchardCore.Localization;

namespace OrchardCore.Infrastructure.Tests;

public class PhoneFormatValidatorTests
{
    private readonly PhoneFormatValidator _validator = new(new StringLocalizer<PhoneFormatValidator>(new NullStringLocalizerFactory()));

    [Theory]
    [InlineData("+14155552671", null, "+14155552671", "US", 1)]
    [InlineData("+1 (415) 555-2671", null, "+14155552671", "US", 1)]
    [InlineData("(415) 555-2671", "US", "+14155552671", "US", 1)]
    [InlineData("01 23 45 67 89", "FR", "+33123456789", "FR", 33)]
    [InlineData("+33 6 12 34 56 78", "US", "+33612345678", "FR", 33)]
    public void Validate_ValidNumber_ReturnsPhoneEntry(string phoneNumber, string defaultRegion, string e164Number, string regionCode, int countryCode)
    {
        var result = _validator.Validate(phoneNumber, defaultRegion);

        Assert.True(result.Succeeded);
        Assert.Equal(e164Number, result.Value.E164Number);
        Assert.Equal(regionCode, result.Value.RegionCode);
        Assert.Equal(countryCode, result.Value.CountryCode);
    }

    [Theory]
    [InlineData(null, null, "Please provide a phone number.")]
    [InlineData(" ", null, "Please provide a phone number.")]
    [InlineData("4155552671", null, "The phone number has a missing or invalid country code. For example, use +1 for the United States.")]
    [InlineData("phone", "US", "The value provided is not a valid phone number.")]
    [InlineData("+1", null, "The value provided is not a valid phone number.")]
    [InlineData("+10000000000", null, "Please provide a valid phone number.")]
    [InlineData("+3312", null, "The phone number is not valid for the detected region (FR).")]
    [InlineData("+336123456789012345678", null, "The phone number is too long.")]
    public void Validate_InvalidNumber_ReturnsError(string phoneNumber, string defaultRegion, string error)
    {
        var result = _validator.Validate(phoneNumber, defaultRegion);

        Assert.False(result.Succeeded);
        Assert.Null(result.Value);
        Assert.Equal(error, Assert.Single(result.Errors).Message.Value);
    }

    [Theory]
    [InlineData("fr-FR", "01 23 45 67 89", "+33123456789")]
    // A neutral culture has no region of its own.
    [InlineData("fr", "01 23 45 67 89", "+33123456789")]
    [InlineData("en", "(415) 555-2671", "+14155552671")]
    [InlineData("fr", "+1 415 555 2671", "+14155552671")]
    [InlineData("", "+1 415 555 2671", "+14155552671")]
    public void ValidateWithCurrentRegion_ValidNumber_UsesRegionOfCurrentUICulture(string culture, string phoneNumber, string e164Number)
    {
        using var _ = CultureScope.Create(culture);

        var result = _validator.ValidateWithCurrentRegion(phoneNumber);

        Assert.True(result.Succeeded);
        Assert.Equal(e164Number, result.Value.E164Number);
    }

    [Fact]
    public void ValidateWithCurrentRegion_InvariantCulture_RequiresCountryCode()
    {
        using var _ = CultureScope.Create(string.Empty);

        Assert.False(_validator.ValidateWithCurrentRegion("(415) 555-2671").Succeeded);
    }
}
