using System.Globalization;
using OrchardCore.ContentFields.Drivers;

namespace OrchardCore.Tests.Modules.OrchardCore.ContentFields;

public class NumericFieldValueTests
{
    private static readonly CultureInfo _greek = CultureInfo.GetCultureInfo("el");
    private static readonly CultureInfo _english = CultureInfo.GetCultureInfo("en");

    [Theory]
    [InlineData("el", "152,52", "152.52", 2)]
    [InlineData("el", "152.52", "152.52", 2)]   // Not 15252.
    [InlineData("en", "13.5", "13.5", 1)]
    [InlineData("en", "13,5", "13.5", 1)]       // Not 135.
    [InlineData("el", "-5,25", "-5.25", 2)]
    [InlineData("el", " 7 ", "7", 0)]
    [InlineData("el", "1.500", "1.5", 3)]       // Three decimals as typed: the field's scale check rejects it.
    public void EitherDecimalSeparatorIsReadAsDecimals(string culture, string text, string expected, int scale)
    {
        Assert.True(NumericFieldDisplayDriver.TryParseValue(text, CultureInfo.GetCultureInfo(culture), out var value));
        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), value);
        Assert.Equal(scale, value.Scale);
    }

    [Theory]
    [InlineData("1.234,56")]
    [InlineData("1,234.56")]
    [InlineData("1 234")]
    [InlineData("€12")]
    [InlineData("abc")]
    public void GroupSeparatorsAndOtherTextAreRejected(string text)
    {
        Assert.False(NumericFieldDisplayDriver.TryParseValue(text, _greek, out _));
        Assert.False(NumericFieldDisplayDriver.TryParseValue(text, _english, out _));
    }

    [Theory]
    [InlineData("12.5000", 2, "el", "12,50")]   // Trailing zeros beyond the scale are trimmed.
    [InlineData("12.5", 2, "el", "12,5")]
    [InlineData("6.8999", 2, "en", "6.8999")]   // Significant decimals beyond the scale stay visible.
    [InlineData("1439", 0, "el", "1439")]
    public void EditorShowsTheValueWithinTheFieldScale(string stored, int scale, string culture, string expected)
        => Assert.Equal(expected, NumericFieldDisplayDriver.FormatValue(decimal.Parse(stored, CultureInfo.InvariantCulture), scale, CultureInfo.GetCultureInfo(culture)));
}
