using Microsoft.AspNetCore.Mvc.Rendering;
using OrchardCore.DisplayManagement.Shapes;
using OrchardCore.Localization;
using OrchardCore.Modules;

namespace OrchardCore.Tests.DisplayManagement;

public class DateTimeShapesTests
{
    private static readonly DateTime _utc = new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(3, "3 days ago")]
    [InlineData(-3, "in 3 days")]
    public void TimeSpan_UtcDate_RendersRelativeTextInTimeTag(int days, string expectedText)
    {
        var shapes = CreateShapes();

        var result = Render(shapes.TimeSpan(_utc, _utc.AddDays(days)));

        Assert.Equal($"<time datetime=\"2026-01-01 10:00:00Z\">{expectedText}</time>", result);
    }

    [Fact]
    public async Task DateTime_LocalTimeZone_RendersLocalTextInTimeTagWithUtcDate()
    {
        var shapes = CreateShapes(TimeSpan.FromHours(2));

        var result = Render(await shapes.DateTime(CreateHtmlHelper(), _utc, "yyyy-MM-dd HH'h'mm"));

        Assert.Equal("<time datetime=\"2026-01-01 10:00:00Z\">2026-01-01 12h00</time>", result);
    }

    [Fact]
    public async Task DateTime_FormatWithHtml_EncodesText()
    {
        var shapes = CreateShapes();

        var result = Render(await shapes.DateTime(CreateHtmlHelper(), _utc, "'<b>'yyyy"));

        Assert.Equal("<time datetime=\"2026-01-01 10:00:00Z\">&lt;b&gt;2026</time>", result);
    }

    private static DateTimeShapes CreateShapes(TimeSpan offset = default)
    {
        var htmlLocalizer = new Mock<IHtmlLocalizer<DateTimeShapes>>();
        htmlLocalizer
            .Setup(localizer => localizer[It.IsAny<string>()])
            .Returns((string name) => NullHtmlLocalizer.Instance[name]);
        htmlLocalizer
            .Setup(localizer => localizer[It.IsAny<string>(), It.IsAny<object[]>()])
            .Returns((string name, object[] arguments) => NullHtmlLocalizer.Instance[name, arguments]);

        var localClock = new Mock<ILocalClock>();
        localClock
            .Setup(clock => clock.ConvertToLocalAsync(It.IsAny<DateTimeOffset>()))
            .ReturnsAsync((DateTimeOffset dateTime) => dateTime.ToOffset(offset));

        return new DateTimeShapes(
            Mock.Of<IClock>(),
            Mock.Of<IStringLocalizer<DateTimeShapes>>(),
            htmlLocalizer.Object,
            localClock.Object);
    }

    private static IHtmlHelper CreateHtmlHelper()
    {
        var htmlHelper = new Mock<IHtmlHelper>();
        htmlHelper
            .Setup(helper => helper.Encode(It.IsAny<string>()))
            .Returns((string value) => HtmlEncoder.Default.Encode(value));
        htmlHelper
            .Setup(helper => helper.Raw(It.IsAny<string>()))
            .Returns((string value) => new HtmlString(value));

        return htmlHelper.Object;
    }

    private static string Render(IHtmlContent content)
    {
        using var writer = new StringWriter();
        content.WriteTo(writer, HtmlEncoder.Default);

        return writer.ToString();
    }
}
