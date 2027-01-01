using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Shapes;
using OrchardCore.Environment.Options;
using OrchardCore.Localization;
using OrchardCore.ResourceManagement;
using OrchardCore.Settings;
using OrchardCore.Settings.Drivers;
using OrchardCore.Settings.ViewModels;

namespace OrchardCore.Tests.Modules.OrchardCore.Settings;

public sealed class SettingsBehaviorTests
{
    private const string MarkupInjection = "x\"><script>alert('cross-user');document.title='XSS-CROSS-USER'</script><link href=\"";

    [Theory]
    [InlineData("https://cdn.example.com")]
    [InlineData("https://Example.com/Foo/")]
    [InlineData("https://example.com/foo%20bar")]
    public void BaseUrls_SetValue_RoundTripUnchanged(string url)
    {
        var site = new SiteSettings
        {
            BaseUrl = url,
            CdnBaseUrl = url,
        };

        Assert.Equal(url, site.BaseUrl);
        Assert.Equal(url, site.CdnBaseUrl);
    }

    [Theory]
    [InlineData("www.example.com")]
    [InlineData("/cdn")]
    [InlineData(MarkupInjection)]
    public void BaseUrls_LegacyInvalidStoredValue_LoadsWithoutThrowing(string url)
    {
        var json = JsonSerializer.Serialize(new { BaseUrl = url, CdnBaseUrl = url });

        var site = JsonSerializer.Deserialize<SiteSettings>(json, JOptions.Default);

        Assert.Equal(url, site.BaseUrl);
        Assert.Equal(url, site.CdnBaseUrl);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task DefaultDriver_UpdateWithEmptyBaseUrls_ClearsThem(string url)
    {
        var site = new SiteSettings
        {
            BaseUrl = "https://example.com",
            CdnBaseUrl = "https://cdn.example.com",
        };
        var updater = CreateUpdater(url, url);

        await CreateDefaultDriver().UpdateAsync(site, CreateUpdateEditorContext(updater));

        Assert.True(updater.ModelState.IsValid);
        Assert.Null(site.BaseUrl);
        Assert.Null(site.CdnBaseUrl);
    }

    [Theory]
    [InlineData("https://example.com", "https://example.com")]
    [InlineData("  https://example.com/foo  ", "https://example.com/foo")]
    public async Task DefaultDriver_UpdateWithValidBaseUrls_StoresThemUnchanged(string url, string expected)
    {
        var site = new SiteSettings();
        var updater = CreateUpdater(url, url);

        await CreateDefaultDriver().UpdateAsync(site, CreateUpdateEditorContext(updater));

        Assert.True(updater.ModelState.IsValid);
        Assert.Equal(expected, site.BaseUrl);
        Assert.Equal(expected, site.CdnBaseUrl);
    }

    [Theory]
    [InlineData("www.example.com")]
    [InlineData("/cdn")]
    [InlineData("//cdn.example.com")]
    [InlineData("ftp://example.com")]
    [InlineData("javascript:alert(1)")]
    [InlineData("https://example.com/?query")]
    [InlineData("https://example.com/#fragment")]
    [InlineData("https://example.com/\"><script>alert(1)</script>")]
    [InlineData(MarkupInjection)]
    public async Task DefaultDriver_UpdateWithInvalidBaseUrls_AddsModelErrors(string url)
    {
        var site = new SiteSettings
        {
            BaseUrl = "https://example.com",
            CdnBaseUrl = "https://cdn.example.com",
        };
        var updater = CreateUpdater(url, url);

        await CreateDefaultDriver().UpdateAsync(site, CreateUpdateEditorContext(updater));

        Assert.False(updater.ModelState.IsValid);
        Assert.True(HasError(updater.ModelState, nameof(SiteSettingsViewModel.BaseUrl)));
        Assert.True(HasError(updater.ModelState, nameof(SiteSettingsViewModel.CdnBaseUrl)));
        Assert.Equal("https://example.com", site.BaseUrl);
        Assert.Equal("https://cdn.example.com", site.CdnBaseUrl);
    }

    [Theory]
    [InlineData("https://cdn.example.com", "https://cdn.example.com/foo.js")]
    [InlineData("https://cdn.example.com/assets", "https://cdn.example.com/assets/foo.js")]
    [InlineData("//cdn.example.com", "//cdn.example.com/foo.js")]
    [InlineData("/cdn", "/cdn/foo.js")]
    public void ResourceOptions_ValidOrLegacyCdnBaseUrl_PrefixesResourceUrls(string cdnBaseUrl, string expected)
    {
        var options = CreateResourceOptions(cdnBaseUrl);

        Assert.Equal(cdnBaseUrl, options.CdnBaseUrl);
        Assert.Equal($"<script src=\"{expected}\"></script>", RenderScript(options));
    }

    [Theory]
    [InlineData(MarkupInjection)]
    [InlineData("https://cdn.example.com/\"><script>alert(1)</script>")]
    [InlineData("https://cdn.example.com/&quot;><script>alert(1)</script>")]
    [InlineData("javascript:alert(1)//")]
    [InlineData("data:text/javascript,alert(1)//")]
    public void ResourceOptions_UnsafeStoredCdnBaseUrl_IsIgnored(string cdnBaseUrl)
    {
        var options = CreateResourceOptions(cdnBaseUrl);

        Assert.Null(options.CdnBaseUrl);
        Assert.Equal("<script src=\"/foo.js\"></script>", RenderScript(options));
    }

    private static bool HasError(ModelStateDictionary modelState, string propertyName)
    {
        // The key is prefixed by the prefix of the driver, when it has one.
        return modelState.Any(entry =>
            entry.Value.Errors.Count > 0 &&
            (entry.Key == propertyName || entry.Key.EndsWith($".{propertyName}", StringComparison.Ordinal)));
    }

    private static ResourceOptions CreateResourceOptions(string cdnBaseUrl)
    {
        var siteService = new Mock<ISiteService>();
        siteService
            .Setup(x => x.GetSiteSettingsAsync())
            .ReturnsAsync(new SiteSettings { CdnBaseUrl = cdnBaseUrl });

        var options = new ResourceOptions();
        new ResourceOptionsConfiguration(siteService.Object, NullLogger<ResourceOptionsConfiguration>.Instance)
            .PostConfigure(string.Empty, options);

        return options;
    }

    private static string RenderScript(ResourceOptions options)
    {
        var resourceDefinition = new ResourceManifest()
            .DefineScript("foo")
            .SetUrl("~/foo.js");

        var settings = new RequireSettings
        {
            DebugMode = false,
            AppendVersion = false,
            CdnBaseUrl = options.CdnBaseUrl,
        };

        using var writer = new StringWriter();
        resourceDefinition.WriteTo(writer, settings, string.Empty, Mock.Of<IFileVersionProvider>());

        return writer.ToString();
    }

    private static DefaultSiteSettingsDisplayDriver CreateDefaultDriver()
    {
        var authorizationService = new Mock<IAuthorizationService>();
        authorizationService
            .Setup(x => x.AuthorizeAsync(
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<object>(),
                It.IsAny<IEnumerable<IAuthorizationRequirement>>()))
            .ReturnsAsync(AuthorizationResult.Success());

        // The driver chains the update requests, so the notifier has to return itself.
        var optionsUpdateNotifier = new Mock<IOptionsUpdateNotifier>();
        optionsUpdateNotifier.SetReturnsDefault(optionsUpdateNotifier.Object);

        return new DefaultSiteSettingsDisplayDriver(
            new HttpContextAccessor { HttpContext = new DefaultHttpContext() },
            authorizationService.Object,
            optionsUpdateNotifier.Object,
            new StringLocalizer<DefaultSiteSettingsDisplayDriver>(new NullStringLocalizerFactory()));
    }

    private static IUpdateModel CreateUpdater(string baseUrl, string cdnBaseUrl)
    {
        var modelState = new ModelStateDictionary();
        var updater = new Mock<IUpdateModel>();
        updater.SetupGet(x => x.ModelState).Returns(modelState);
        updater
            .Setup(x => x.TryUpdateModelAsync(It.IsAny<SiteSettingsViewModel>(), It.IsAny<string>()))
            .Callback<SiteSettingsViewModel, string>((model, _) =>
            {
                model.SiteName = "Site";
                model.PageSize = 10;
                model.BaseUrl = baseUrl;
                model.CdnBaseUrl = cdnBaseUrl;
            })
            .ReturnsAsync(true);

        return updater.Object;
    }

    private static UpdateEditorContext CreateUpdateEditorContext(IUpdateModel updater)
    {
        return new UpdateEditorContext(new Shape(), DefaultSiteSettingsDisplayDriver.GroupId, false, string.Empty, null, null, updater);
    }
}
