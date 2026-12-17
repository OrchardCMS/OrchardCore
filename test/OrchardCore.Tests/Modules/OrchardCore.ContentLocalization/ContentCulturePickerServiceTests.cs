using Microsoft.AspNetCore.Builder;
using Microsoft.Net.Http.Headers;
using OrchardCore.Admin;
using OrchardCore.ContentLocalization;
using OrchardCore.ContentLocalization.Services;
using OrchardCore.Localization;

namespace OrchardCore.Tests.Modules.OrchardCore.ContentLocalization;

public class ContentCulturePickerServiceTests
{
    [Theory]
    [InlineData("https", true)]
    [InlineData("http", false)]
    public void SetContentCulturePickerCookie_Scheme_SetsHttpOnlyAndSecureOnHttps(string scheme, bool expectedSecure)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Scheme = scheme;
        httpContext.Request.Host = new HostString("localhost");

        var service = new ContentCulturePickerService(
            autorouteEntries: null,
            localizationEntries: null,
            siteService: null,
            new HttpContextAccessor { HttpContext = httpContext },
            Options.Create(new CulturePickerOptions()),
            Options.Create(new RequestLocalizationOptions()));

        service.SetContentCulturePickerCookie("fr");

        // The first header deletes the previous cookie, the last one sets the new culture.
        var setCookie = SetCookieHeaderValue.Parse(httpContext.Response.Headers.SetCookie
            .Last(cookie => cookie.StartsWith($"{CookieRequestCultureProvider.DefaultCookieName}=", StringComparison.Ordinal)));

        Assert.Equal(CookieRequestCultureProvider.MakeCookieValue(new RequestCulture("fr")), Uri.UnescapeDataString(setCookie.Value.Value));
        Assert.True(setCookie.HttpOnly);
        Assert.Equal(expectedSecure, setCookie.Secure);
    }

    [Fact]
    public void SetContentCulturePickerCookie_AdminCulturePicker_WritesTheVisitorCultureCookie()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Scheme = "https";
        httpContext.Request.Host = new HostString("localhost");

        // The admin culture picker adds its provider first, a derived 'CookieRequestCultureProvider' with its own cookie.
        var requestLocalizationOptions = new RequestLocalizationOptions();
        requestLocalizationOptions.RequestCultureProviders.Insert(0, new AdminCookieCultureProvider(
            new LocalizationCookieOptions { AdminCulture = "custom_admin_culture" },
            new AdminOptions()));

        requestLocalizationOptions.RequestCultureProviders
            .OfType<CookieRequestCultureProvider>()
            .Single(provider => provider.GetType() == typeof(CookieRequestCultureProvider))
            .CookieName = "custom_culture";

        var service = new ContentCulturePickerService(
            autorouteEntries: null,
            localizationEntries: null,
            siteService: null,
            new HttpContextAccessor { HttpContext = httpContext },
            Options.Create(new CulturePickerOptions()),
            Options.Create(requestLocalizationOptions));

        service.SetContentCulturePickerCookie("fr");

        var setCookies = httpContext.Response.Headers.SetCookie
            .Select(cookie => SetCookieHeaderValue.Parse(cookie).Name.Value)
            .ToList();

        Assert.Contains("custom_culture", setCookies);
        Assert.DoesNotContain("custom_admin_culture", setCookies);
    }
}
