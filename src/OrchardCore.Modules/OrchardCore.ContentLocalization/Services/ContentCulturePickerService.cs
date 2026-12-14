using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Options;
using OrchardCore.ContentLocalization.Models;
using OrchardCore.ContentManagement.Routing;
using OrchardCore.Settings;

namespace OrchardCore.ContentLocalization.Services;

public class ContentCulturePickerService : IContentCulturePickerService
{
    private readonly IAutorouteEntries _autorouteEntries;
    private readonly ILocalizationEntries _localizationEntries;
    private readonly ISiteService _siteService;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly CulturePickerOptions _culturePickerOptions;
    private readonly string _cookieName;

    public ContentCulturePickerService(
        IAutorouteEntries autorouteEntries,
        ILocalizationEntries localizationEntries,
        ISiteService siteService,
        IHttpContextAccessor httpContextAccessor,
        IOptions<CulturePickerOptions> culturePickerOptions,
        IOptions<RequestLocalizationOptions> requestLocalizationOptions)
    {
        _autorouteEntries = autorouteEntries;
        _localizationEntries = localizationEntries;
        _siteService = siteService;
        _httpContextAccessor = httpContextAccessor;
        _culturePickerOptions = culturePickerOptions.Value;
        // Use the cookie read by the request localization, its name is configured by the 'OrchardCore.Localization' module.
        // Only the provider reading the visitor culture, not a derived one, e.g. the 'AdminCookieCultureProvider' that the
        // admin culture picker adds first.
        _cookieName = requestLocalizationOptions.Value.RequestCultureProviders
            .OfType<CookieRequestCultureProvider>()
            .FirstOrDefault(provider => provider.GetType() == typeof(CookieRequestCultureProvider))?.CookieName
            ?? CookieRequestCultureProvider.DefaultCookieName;
    }

    public async Task<string> GetContentItemIdFromRouteAsync(PathString url)
    {
        if (!url.HasValue)
        {
            url = "/";
        }

        string contentItemId = null;

        if (url == "/")
        {
            // get contentItemId from homeroute
            var siteSettings = await _siteService.GetSiteSettingsAsync();
            contentItemId = siteSettings.HomeRoute["contentItemId"]?.ToString();
        }
        else
        {
            // Try to get from autorouteEntries.
            // This should not consider contained items, so will redirect to the parent item.
            (var found, var entry) = await _autorouteEntries.TryGetEntryByPathAsync(url.Value);

            if (found)
            {
                contentItemId = entry.ContentItemId;
            }
        }

        if (string.IsNullOrEmpty(contentItemId))
        {
            return null;
        }

        return contentItemId;
    }

    public async Task<LocalizationEntry> GetLocalizationFromRouteAsync(PathString url)
    {
        var contentItemId = await GetContentItemIdFromRouteAsync(url);

        if (!string.IsNullOrEmpty(contentItemId))
        {
            (var found, var localization) = await _localizationEntries.TryGetLocalizationAsync(contentItemId);

            if (found)
            {
                return localization;
            }
        }

        return null;
    }

    public async Task<IEnumerable<LocalizationEntry>> GetLocalizationsFromRouteAsync(PathString url)
    {
        var contentItemId = await GetContentItemIdFromRouteAsync(url);

        if (!string.IsNullOrEmpty(contentItemId))
        {
            (var found, var localization) = await _localizationEntries.TryGetLocalizationAsync(contentItemId);

            if (found)
            {
                return await _localizationEntries.GetLocalizationsAsync(localization.LocalizationSet);
            }
        }

        return [];
    }

    public void SetContentCulturePickerCookie(string targetCulture)
    {
        var httpContext = _httpContextAccessor.HttpContext;
        var response = httpContext.Response;
        // Set the cookie to handle redirecting to a custom controller
        response.Cookies.Delete(_cookieName);
        response.Cookies.Append(
            _cookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(targetCulture)),
            new CookieOptions
            {
                Expires = DateTime.UtcNow.AddDays(_culturePickerOptions.CookieLifeTime),
                // The culture cookie is only read on the server by the 'CookieRequestCultureProvider'.
                HttpOnly = true,
                Secure = httpContext.Request.IsHttps,
            }
        );
    }
}
