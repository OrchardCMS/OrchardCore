using Microsoft.Extensions.Options;
using OrchardCore.Admin.Models;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Settings;

namespace OrchardCore.Admin.Configuration;

/// <summary>
/// Applies the success notifications delay stored in the site settings on top of the value bound from
/// the <c>OrchardCore:Notifier</c> configuration section.
/// </summary>
/// <remarks>
/// What an administrator picks in <b>Configuration → Settings → Admin</b> wins over the value configured for the
/// tenant. The monitor cache is refreshed by <see cref="Environment.Options.IOptionsUpdateNotifier"/> once the
/// settings update commits.
/// </remarks>
public sealed class NotifierOptionsConfiguration : IConfigureOptions<NotifierOptions>
{
    private readonly ISiteService _siteService;

    public NotifierOptionsConfiguration(ISiteService siteService)
    {
        _siteService = siteService;
    }

    public void Configure(NotifierOptions options)
    {
        var settings = _siteService.GetSettings<AdminSettings>();

        // An empty setting inherits the configured value, and 0 keeps the notifications displayed.
        if (settings.SuccessNotificationDismissalMilliseconds is { } milliseconds)
        {
            options.SuccessDismissalMilliseconds = milliseconds > 0 ? milliseconds : null;
        }
    }
}
