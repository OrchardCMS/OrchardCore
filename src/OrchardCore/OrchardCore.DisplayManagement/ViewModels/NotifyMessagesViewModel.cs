using OrchardCore.DisplayManagement.Notify;

namespace OrchardCore.DisplayManagement.ViewModels;

/// <summary>
/// The model of the <c>NotifyMessages</c> shape, that renders a <c>Message</c> shape for each notification.
/// </summary>
public class NotifyMessagesViewModel
{
    /// <summary>
    /// The notifications to render.
    /// </summary>
    public IEnumerable<NotifyEntry> Entries { get; set; } = [];
}
