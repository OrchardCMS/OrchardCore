using Microsoft.Extensions.Options;
using OrchardCore.Admin;
using OrchardCore.Settings;

namespace OrchardCore.Seo.Services;

/// <summary>
/// Adds the rules of the <see cref="RobotsSettings"/> to the <c>robots.txt</c> file.
/// </summary>
public sealed class SiteSettingsRobotsHandler : IRobotsHandler
{
    private readonly ISiteService _siteService;
    private readonly AdminOptions _adminOptions;

    /// <summary>
    /// Initializes a new instance of the <see cref="SiteSettingsRobotsHandler"/> class.
    /// </summary>
    /// <param name="siteService">The site service.</param>
    /// <param name="adminOptions">The admin options, holding the prefix of the admin URLs.</param>
    public SiteSettingsRobotsHandler(
        ISiteService siteService,
        IOptions<AdminOptions> adminOptions)
    {
        _siteService = siteService;
        _adminOptions = adminOptions.Value;
    }

    /// <inheritdoc/>
    public async Task BuildAsync(RobotsBuilder builder)
    {
        var settings = await _siteService.GetSettingsAsync<RobotsSettings>();

        if (settings.AllowAllAgents)
        {
            builder.ForAllUserAgents();
        }

        if (settings.DisallowAdmin)
        {
            builder.ForAllUserAgents().Disallow($"/{_adminOptions.AdminUrlPrefix}");
        }

        builder.Parse(settings.AdditionalRules);
    }
}
