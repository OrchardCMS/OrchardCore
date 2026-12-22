using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace OrchardCore.DisplayManagement.Notify;

public class Notifier : INotifier
{
    private readonly List<NotifyEntry> _entries = [];
    private readonly ILogger _logger;
    private readonly IOptionsMonitor<NotifierOptions> _options;

    public Notifier(ILogger<Notifier> logger)
        : this(logger, options: null)
    {
    }

    public Notifier(ILogger<Notifier> logger, IOptionsMonitor<NotifierOptions> options)
    {
        _logger = logger;
        _options = options;
    }

    public ValueTask AddAsync(NotifyType type, LocalizedHtmlString message)
        => AddAsync(type, message, context: null);

    public ValueTask AddAsync(NotifyType type, LocalizedHtmlString message, NotifyContext context)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            // The name is the message before its arguments are applied, which can hold personal data such as an email address.
            _logger.LogInformation("Notification '{NotificationType}' with message '{NotificationMessage}'", type, message?.Name);
        }

        var dismissalMilliseconds = context?.DismissalMilliseconds;

        // A success notification without options of its own uses the configured default delay.
        if (context is null && type == NotifyType.Success && _options?.CurrentValue.SuccessDismissalSeconds is > 0 and var defaultSeconds)
        {
            dismissalMilliseconds = defaultSeconds * 1000;
        }

        _entries.Add(new NotifyEntry
        {
            Type = type,
            Message = message,
            DismissalMilliseconds = dismissalMilliseconds,
        });

        return ValueTask.CompletedTask;
    }

    public IList<NotifyEntry> List()
        => _entries;
}
