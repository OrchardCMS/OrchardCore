using OrchardCore.ContentManagement;
using OrchardCore.Infrastructure.Html;
using OrchardCore.Menu;
using OrchardCore.Menu.Models;

namespace OrchardCore.Tests.Modules.OrchardCore.Menu;

public class HtmlMenuItemSecurityTests
{
    [Theory]
    [InlineData("/", true)]
    [InlineData("/relative/path?value=1#fragment", true)]
    [InlineData("https://example.com/path", true)]
    [InlineData("#section", true)]
    [InlineData("~/about", true)]
    [InlineData("/search?q=a+b", true)]
    [InlineData("/search?q=a b&tag={x}|y", true)]
    [InlineData("/caf\u00e9", true)]
    [InlineData("/it's", true)]
    [InlineData("https://example.com/#/route", true)]
    [InlineData("mailto:info@orchardcore.net", true)]
    [InlineData("tel:+15551234567", true)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("JaVaScRiPt:alert(1)", false)]
    [InlineData(" javascript:alert(1)", false)]
    [InlineData("java\tscript:alert(1)", false)]
    [InlineData("vbscript:msgbox(1)", false)]
    [InlineData("data:text/html,<script>alert(1)</script>", false)]
    [InlineData("http://[", false)]
    public void IsSafeUrl_ValidatesSchemesWithoutThrowing(string url, bool expected)
    {
        var sanitizer = CreateSanitizer();

        Assert.Equal(expected, MenuShapes.IsSafeUrl(url, sanitizer));
    }

    [Fact]
    public void CreateSafeMenuItem_SanitizesCloneWithoutChangingPersistedSource()
    {
        var contentItem = new ContentItem();
        contentItem.Apply(
            nameof(HtmlMenuItemPart),
            new HtmlMenuItemPart
            {
                Html = "<script>alert('xss')</script><strong>Safe</strong>",
                Url = "javascript:alert(1)",
            });

        var safeContentItem = MenuShapes.CreateSafeMenuItem(contentItem, true, CreateSanitizer());

        Assert.True(contentItem.TryGet<HtmlMenuItemPart>(out var originalPart));
        Assert.Equal("<script>alert('xss')</script><strong>Safe</strong>", originalPart.Html);
        Assert.Equal("javascript:alert(1)", originalPart.Url);
        Assert.True(safeContentItem.TryGet<HtmlMenuItemPart>(out var safePart));
        Assert.Equal("<strong>Safe</strong>", safePart.Html);
        Assert.Equal(string.Empty, safePart.Url);
    }

    [Fact]
    public void CreateSafeMenuItem_PreservesTrustedHtmlWhenSanitizationIsDisabled()
    {
        const string html = "<p>Safe</p><script>alert(1)</script>";
        var contentItem = new ContentItem();
        contentItem.Weld(new HtmlMenuItemPart
        {
            Html = html,
            Url = "/safe",
        });

        var safeContentItem = MenuShapes.CreateSafeMenuItem(contentItem, false, CreateSanitizer());

        Assert.True(safeContentItem.TryGet<HtmlMenuItemPart>(out var safePart));
        Assert.Equal(html, safePart.Html);
        Assert.Equal("/safe", safePart.Url);
    }

    private static IHtmlSanitizerService CreateSanitizer()
    {
        var services = new ServiceCollection();
        services.AddOptions<HtmlSanitizerOptions>();
        // The schemes that 'AddHtmlSanitizer()' allows in addition to the default ones.
        services.ConfigureHtmlSanitizer(sanitizer =>
        {
            sanitizer.AllowedSchemes.Add("mailto");
            sanitizer.AllowedSchemes.Add("tel");
        });
        services.AddScoped<IHtmlSanitizerService, HtmlSanitizerService>();

        return services.BuildServiceProvider().GetRequiredService<IHtmlSanitizerService>();
    }
}
