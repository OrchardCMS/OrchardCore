using OrchardCore.Media.Core.Helpers;

namespace OrchardCore.Tests.Media;

public class FileSizeHelperTests
{
    private readonly Mock<IStringLocalizer<FileSizeHelper>> _stringLocalizerMock;

    public FileSizeHelperTests()
    {
        _stringLocalizerMock = new Mock<IStringLocalizer<FileSizeHelper>>();
        _stringLocalizerMock.Setup(x => x[It.IsAny<string>()])
            .Returns((string key) => new LocalizedString(key, key));

        _stringLocalizerMock.Setup(x => x[It.IsAny<string>(), It.IsAny<object[]>()])
            .Returns((string key, object[] args) => new LocalizedString(key, string.Format(key, args)));
    }

    [Fact]
    public void ZeroBytes_Returns_0_KB()
    {
        // Arrange
        var fileSizeHelper = new FileSizeHelper(_stringLocalizerMock.Object);

        // Act
        var result = fileSizeHelper.FormatSize(0);

        // Assert
        Assert.Equal("0 KB", result);
    }

    [Fact]
    public void NegativeBytes_Prefixes_Minus()
    {
        // Arrange
        var fileSizeHelper = new FileSizeHelper(_stringLocalizerMock.Object);

        // Act
        var result = fileSizeHelper.FormatSize(-1024);

        // Assert
        Assert.Equal("-1 KB", result);
    }

    [Theory]
    [InlineData(-1023, "-1023 B")]
    [InlineData(-1000, "-1000 B")]
    [InlineData(-500, "-500 B")]
    [InlineData(-1, "-1 B")]
    [InlineData(1, "1 B")]
    [InlineData(500, "500 B")]
    [InlineData(1000, "1000 B")]
    [InlineData(1023, "1023 B")]
    public void BytesLessThan1KB_Uses_B_Unit(long bytes, string expected)
    {
        // Arrange
        var fileSizeHelper = new FileSizeHelper(_stringLocalizerMock.Object);

        // Act & Assert
        Assert.Equal(expected, fileSizeHelper.FormatSize(bytes));
    }

    [Theory]
    [InlineData(long.MinValue, "-8 EB")]
    [InlineData(long.MaxValue, "8 EB")]
    public void BytesAtLongLimits_Uses_EB_Unit(long bytes, string expected)
    {
        // Arrange
        var fileSizeHelper = new FileSizeHelper(_stringLocalizerMock.Object);

        // Act & Assert
        Assert.Equal(expected, fileSizeHelper.FormatSize(bytes));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void ExactUnitSizes_AreFormattedWithTheirUnits(int sign)
    {
        // Arrange
        var fileSizeHelper = new FileSizeHelper(_stringLocalizerMock.Object);

        const long KB = 1024L;
        const long MB = KB * KB;
        const long GB = MB * KB;
        const long TB = GB * KB;
        const long PB = TB * KB;
        const long EB = PB * KB;

        // Act & Assert
        Assert.Equal($"{sign} KB", fileSizeHelper.FormatSize(sign * KB));
        Assert.Equal($"{sign} MB", fileSizeHelper.FormatSize(sign * MB));
        Assert.Equal($"{sign} GB", fileSizeHelper.FormatSize(sign * GB));
        Assert.Equal($"{sign} TB", fileSizeHelper.FormatSize(sign * TB));
        Assert.Equal($"{sign} PB", fileSizeHelper.FormatSize(sign * PB));
        Assert.Equal($"{sign} EB", fileSizeHelper.FormatSize(sign * EB));
    }

    [Theory]
    [InlineData(1024, "1 KB")]
    [InlineData(1025, "1 KB")]
    [InlineData(1048575, "1024 KB")]
    [InlineData(1048576, "1 MB")]
    [InlineData(1048577, "1 MB")]
    [InlineData(-1024, "-1 KB")]
    [InlineData(-1025, "-1 KB")]
    [InlineData(-1048575, "-1024 KB")]
    [InlineData(-1048576, "-1 MB")]
    [InlineData(-1048577, "-1 MB")]
    public void BytesAtUnitBoundaries_Uses_UnroundedSizeToSelectUnit(long bytes, string expected)
    {
        // Arrange
        var fileSizeHelper = new FileSizeHelper(_stringLocalizerMock.Object);

        // Act & Assert
        Assert.Equal(expected, fileSizeHelper.FormatSize(bytes));
    }

    [Theory]
    [InlineData(1264, 1.23)]
    [InlineData(1270, 1.24)]
    [InlineData(1152, 1.12)]
    [InlineData(1408, 1.38)]
    [InlineData(-1264, -1.23)]
    [InlineData(-1270, -1.24)]
    [InlineData(-1152, -1.12)]
    [InlineData(-1408, -1.38)]
    public void DefaultDigits_RoundsToTwoDecimalPlacesUsingMidpointToEven(long bytes, double expected)
    {
        // Arrange
        var fileSizeHelper = new FileSizeHelper(_stringLocalizerMock.Object);

        // Act & Assert
        Assert.Equal($"{expected.ToString(CultureInfo.CurrentCulture)} KB", fileSizeHelper.FormatSize(bytes));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void NegativeDigits_ForNonZeroBytes_ThrowsArgumentOutOfRangeException(int digits)
    {
        // Arrange
        var fileSizeHelper = new FileSizeHelper(_stringLocalizerMock.Object);

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => fileSizeHelper.FormatSize(1024, digits));
    }

    [Fact]
    public void DigitsParameter_IsHandledCorrectly()
    {
        // Arrange
        var fileSizeHelper = new FileSizeHelper(_stringLocalizerMock.Object);

        // Act & Assert
        Assert.Equal("2 KB", fileSizeHelper.FormatSize(1536, digits: 0));
        Assert.Equal($"{Math.Round(1536d / 1024, 5).ToString(CultureInfo.CurrentCulture)} KB", fileSizeHelper.FormatSize(1536, digits: 5));
    }
}
