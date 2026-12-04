namespace OrchardCore.DisplayManagement.Notify;

/// <summary>
/// The defaults applied by <see cref="Notifier"/> to the notifications that do not set their own options.
/// </summary>
/// <remarks>
/// Configurable per tenant from <c>appsettings.json</c>:
/// <code>
/// {
///   "OrchardCore": {
///     "Notifier": {
///       "SuccessDismissalMilliseconds": 8000
///     }
///   }
/// }
/// </code>
/// When the Admin feature is enabled, an administrator can override it from <b>Configuration → Settings → Admin</b>.
/// </remarks>
public class NotifierOptions
{
    /// <summary>
    /// The auto-dismiss delay, in milliseconds, of the success notifications added without a delay of their own,
    /// e.g. with <see cref="NotifierExtensions.SuccessAsync(INotifier, Microsoft.AspNetCore.Mvc.Localization.LocalizedHtmlString)"/>.
    /// When <see langword="null"/>, the default, or <c>0</c>, they stay displayed until the user closes them, so that
    /// everyone has the time to read them.
    /// </summary>
    public int? SuccessDismissalMilliseconds { get; set; }
}
