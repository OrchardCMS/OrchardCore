using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Environment.Cache;
using OrchardCore.Environment.Options;
using OrchardCore.Localization;
using OrchardCore.Mvc.ModelBinding;
using OrchardCore.Navigation;
using OrchardCore.ResourceManagement;
using OrchardCore.Settings.ViewModels;

namespace OrchardCore.Settings.Drivers;

public sealed class DefaultSiteSettingsDisplayDriver : DisplayDriver<ISite>
{
    public const string GroupId = "general";

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IAuthorizationService _authorizationService;
    private readonly IOptionsUpdateNotifier _optionsUpdateNotifier;
    internal readonly IStringLocalizer S;

    public DefaultSiteSettingsDisplayDriver(
        IHttpContextAccessor httpContextAccessor,
        IAuthorizationService authorizationService,
        IOptionsUpdateNotifier optionsUpdateNotifier,
        IStringLocalizer<DefaultSiteSettingsDisplayDriver> stringLocalizer)
    {
        _httpContextAccessor = httpContextAccessor;
        _authorizationService = authorizationService;
        _optionsUpdateNotifier = optionsUpdateNotifier;
        S = stringLocalizer;
    }

    public override async Task<IDisplayResult> EditAsync(ISite site, BuildEditorContext context)
    {
        if (!IsGeneralGroup(context))
        {
            return null;
        }

        if (!await _authorizationService.AuthorizeAsync(
            _httpContextAccessor.HttpContext?.User,
            SettingsPermissions.ManageGeneralSettings))
        {
            return null;
        }

        var result = Combine(
            Initialize<SiteSettingsViewModel>("Settings_Edit__Site", model => PopulateProperties(site, model))
                .Location(l => l.Zone("Content", "1").Tab(SettingsLocalizationSources.Site, "10").Card(CommonLocalizationSources.General, "10"))
                .OnGroup(GroupId),
            Initialize<SiteSettingsViewModel>("Settings_Edit__TimeZone", model => PopulateProperties(site, model))
                .Location(l => l.Zone("Content", "2").Tab(SettingsLocalizationSources.Site, "10").Card(SettingsLocalizationSources.RegionalSettings, "20"))
                .OnGroup(GroupId),
            Initialize<SiteSettingsViewModel>("Settings_Edit__Pagination", model => PopulateProperties(site, model))
                .Location(l => l.Zone("Content", "3").Tab(SettingsLocalizationSources.Site, "10").Card(SettingsLocalizationSources.Pagination, "30"))
                .OnGroup(GroupId),
            Initialize<SiteSettingsViewModel>("Settings_Edit__Resources", model => PopulateProperties(site, model))
                .Location(l => l.Zone("Content", "1").Tab(SettingsLocalizationSources.Resources, "20").Card(SettingsLocalizationSources.ScriptsAndStylesheets, "10"))
                .OnGroup(GroupId),
            Initialize<SiteSettingsViewModel>("Settings_Edit__Cache", model => PopulateProperties(site, model))
                .Location(l => l.Zone("Content", "1").Tab(SettingsLocalizationSources.Cache, "30").Card(SettingsLocalizationSources.DynamicCache, "10"))
                .OnGroup(GroupId)
        );

        return result;
    }

    public override async Task<IDisplayResult> UpdateAsync(ISite site, UpdateEditorContext context)
    {
        if (!IsGeneralGroup(context))
        {
            return null;
        }

        if (!await _authorizationService.AuthorizeAsync(
            _httpContextAccessor.HttpContext?.User,
            SettingsPermissions.ManageGeneralSettings))
        {
            return null;
        }

        var model = new SiteSettingsViewModel();

        await context.Updater.TryUpdateModelAsync(model, Prefix);

        var resourceSettingsChanged =
            site.UseCdn != model.UseCdn ||
            site.CdnBaseUrl != model.CdnBaseUrl ||
            site.ResourceDebugMode != model.ResourceDebugMode ||
            site.AppendVersion != model.AppendVersion;

        var pagerSettingsChanged =
            site.PageSize != model.PageSize ||
            site.AllowPageSizeSelection != model.AllowPageSizeSelection;

        var cacheSettingsChanged = site.CacheMode != model.CacheMode;

        var previousPageSizeOptions = site.PageSizeOptions;

        site.SiteName = model.SiteName;
        site.PageTitleFormat = model.PageTitleFormat;
        site.TimeZoneId = model.TimeZone;
        site.PageSize = model.PageSize.Value;
        site.AllowPageSizeSelection = model.AllowPageSizeSelection;
        site.UseCdn = model.UseCdn;
        site.ResourceDebugMode = model.ResourceDebugMode;
        site.AppendVersion = model.AppendVersion;
        site.CacheMode = model.CacheMode;

        if (ValidateUri(model.BaseUrl, restrictScheme: true))
        {
            site.BaseUrl = model.BaseUrl;
        }
        else if (!string.IsNullOrEmpty(model.BaseUrl))
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.BaseUrl), S["The base URL must be a fully qualified URL."]);
        }

        // The site base URL is always HTTP or HTTPS, while the CDN base URL could be something else (like FTP) as well.
        if (ValidateUri(model.CdnBaseUrl, restrictScheme: false))
        {
            site.CdnBaseUrl = model.CdnBaseUrl;
        }
        else if (!string.IsNullOrEmpty(model.CdnBaseUrl))
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.CdnBaseUrl), S["The CDN base URL must be a fully qualified URL."]);
        }

        if (model.PageSize.Value < 1)
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.PageSize), S["The page size must be greater than zero."]);
        }

        if (site.MaxPageSize > 0 && model.PageSize.Value > site.MaxPageSize)
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.PageSize), S["The page size must be less than or equal to {0}.", site.MaxPageSize]);
        }

        if (TryParsePageSizeOptions(model.PageSizeOptions, out var pageSizeOptions))
        {
            site.PageSizeOptions = pageSizeOptions;

            if (model.AllowPageSizeSelection && pageSizeOptions.Length == 0)
            {
                context.Updater.ModelState.AddModelError(Prefix, nameof(model.PageSizeOptions), S["Enter at least one page size when page size selection is allowed."]);
            }

            if (site.MaxPageSize > 0 && Array.Exists(pageSizeOptions, size => size > site.MaxPageSize))
            {
                context.Updater.ModelState.AddModelError(Prefix, nameof(model.PageSizeOptions), S["The page size options must be less than or equal to {0}.", site.MaxPageSize]);
            }
        }
        else
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.PageSizeOptions), S["The page size options must be a comma-separated list of positive numbers."]);
        }

        if (!context.Updater.ModelState.IsValid)
        {
            return await EditAsync(site, context);
        }

        // Refresh the options built from these settings, so that they apply without restarting the tenant.
        if (resourceSettingsChanged)
        {
            // 'ResourceManagementOptions' is built from 'ResourceOptions', so it has to be refreshed after it.
            _optionsUpdateNotifier
                .RequestUpdate<ResourceOptions>()
                .RequestUpdate<ResourceManagementOptions>();
        }

        if (pagerSettingsChanged || !(previousPageSizeOptions ?? []).SequenceEqual(site.PageSizeOptions ?? []))
        {
            _optionsUpdateNotifier.RequestUpdate<PagerOptions>();
        }

        if (cacheSettingsChanged)
        {
            _optionsUpdateNotifier.RequestUpdate<CacheOptions>();
        }

        return await EditAsync(site, context);
    }

    private static void PopulateProperties(ISite site, SiteSettingsViewModel model)
    {
        model.SiteName = site.SiteName;
        model.PageTitleFormat = site.PageTitleFormat;
        model.BaseUrl = site.BaseUrl;
        model.TimeZone = site.TimeZoneId;
        model.PageSize = site.PageSize;
        model.AllowPageSizeSelection = site.AllowPageSizeSelection;
        model.PageSizeOptions = site.PageSizeOptions is { Length: > 0 }
            ? string.Join(", ", site.PageSizeOptions)
            : string.Empty;
        model.MaxPageSize = site.MaxPageSize;
        model.UseCdn = site.UseCdn;
        model.CdnBaseUrl = site.CdnBaseUrl;
        model.ResourceDebugMode = site.ResourceDebugMode;
        model.AppendVersion = site.AppendVersion;
        model.CacheMode = site.CacheMode;
    }

    private static bool IsGeneralGroup(BuildEditorContext context)
        => context.GroupId.Equals(GroupId, StringComparison.OrdinalIgnoreCase);

    private static bool TryParsePageSizeOptions(string value, out int[] result)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            result = [];

            return true;
        }

        var tokens = value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var sizes = new List<int>();

        foreach (var token in tokens)
        {
            if (!int.TryParse(token, out var size) || size <= 0)
            {
                result = null;

                return false;
            }

            sizes.Add(size);
        }

        // Always persist a sorted, distinct list.
        result = sizes.Distinct().Order().ToArray();

        return true;
    }

    /// <summary>
    /// Checks if the provided <paramref name="url"/> is a valid <see cref="Uri"/> and a suitable base URL. The latter
    /// means that it should end with the path and not contain any query or hash parameters.   
    /// </summary>
    /// <param name="url">Raw value to validate</param>
    /// <param name="restrictScheme">If <see langword="true"/>, only HTTP and HTTPS URLs are allowed.</param>
    private static bool ValidateUri(string url, bool restrictScheme) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
        (!restrictScheme || uri.Scheme is "http" or "https") &&
        string.IsNullOrEmpty(uri.Query) &&
        string.IsNullOrEmpty(uri.Fragment);
}
