using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using OrchardCore.Entities;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Utilities;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Notifications.Models;
using OrchardCore.Notifications.ViewModels;

namespace OrchardCore.Notifications.Drivers;

public sealed class NotificationDisplayDriver : DisplayDriver<Notification>
{
    private readonly INotificationVisibilityEvaluator _visibilityEvaluator;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly NotificationTypeOptions _notificationTypeOptions;

    public NotificationDisplayDriver(
        INotificationVisibilityEvaluator visibilityEvaluator,
        IHttpContextAccessor httpContextAccessor,
        IOptions<NotificationTypeOptions> notificationTypeOptions)
    {
        _visibilityEvaluator = visibilityEvaluator;
        _httpContextAccessor = httpContextAccessor;
        _notificationTypeOptions = notificationTypeOptions.Value;
    }

    public override async Task<IDisplayResult> DisplayAsync(Notification notification, BuildDisplayContext context)
    {
        var isRead = notification.TryGet<NotificationReadInfo>(out var readInfo) && readInfo.IsRead;
        var visibility = await _visibilityEvaluator.EvaluateAsync(notification, _httpContextAccessor.HttpContext?.User);

        _notificationTypeOptions.Types.TryGetValue(notification.Type ?? string.Empty, out var typeDescriptor);

        var model = new NotificationViewModel(notification)
        {
            IsRead = isRead,
            Visibility = visibility,
            TypeDescriptor = typeDescriptor,
        };

        // The templates of the notification also need to know what the user can see.
        context.Shape.Model = model;

        if (context.DisplayType is OrchardCoreConstants.DisplayType.SummaryAdmin or OrchardCoreConstants.DisplayType.SummaryAdminGrid)
        {
            context.Shape.Classes.Add(isRead ? NotificationsAdminList.ReadCssClass : NotificationsAdminList.UnreadCssClass);
        }

        // Lets a module render its own notifications with a template, for example 'Notification-Mention.Header.cshtml'.
        // A restricted notification keeps the default templates, which don't show its content.
        if (!string.IsNullOrEmpty(notification.Type) && visibility != NotificationVisibility.Restricted)
        {
            var encodedType = notification.Type.EncodeAlternateElement();

            context.Shape.AddAlternate($"Notification__{encodedType}");
            context.Shape.AddAlternate($"{context.Shape.Type}__{encodedType}");
        }

        var results = new List<IDisplayResult>
        {
            View("NotificationsCheckbox_SummaryAdmin", model)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Checkbox:1")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Select:1"),
            View("NotificationsMeta_SummaryAdmin", model)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Meta:20")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Received:20")
                .Location(OrchardCoreConstants.DisplayType.DetailAdmin, "Meta:20"),
            View("NotificationsMeta_Header", model)
                .Location(NotificationConstants.DisplayTypes.Header, "Meta:20"),
            View("NotificationsActions_DetailAdmin", model)
                .Location(OrchardCoreConstants.DisplayType.DetailAdmin, "Actions:5"),
            View("NotificationsActions_SummaryAdmin", model)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Actions:5")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Actions:5"),
            View("NotificationsButtonActions_SummaryAdmin", model)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "ActionsMenu:10")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "ActionsMenu:10"),
        };

        if (visibility == NotificationVisibility.Restricted)
        {
            results.Add(View("NotificationsRestricted_SummaryAdmin", model)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Content:1")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Subject:1")
                .Location(NotificationConstants.DisplayTypes.Header, "Content:1")
                .Location(OrchardCoreConstants.DisplayType.DetailAdmin, "Content:1"));
        }
        else
        {
            results.Add(View("NotificationsSubject_SummaryAdmin", model)
                .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Content:1")
                .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Subject:1"));
            results.Add(View("NotificationsSubject_Header", model)
                .Location(NotificationConstants.DisplayTypes.Header, "Content:1"));

            if (typeDescriptor != null)
            {
                results.Add(View("NotificationsType_SummaryAdmin", model)
                    .Location(OrchardCoreConstants.DisplayType.SummaryAdmin, "Tags:5")
                    .Location(OrchardCoreConstants.DisplayType.SummaryAdminGrid, "Subject:5")
                    .Location(OrchardCoreConstants.DisplayType.DetailAdmin, "Meta:10"));
                results.Add(View("NotificationsType_Header", model)
                    .Location(NotificationConstants.DisplayTypes.Header, "Meta:10"));
            }

            results.Add(View("NotificationsBody_DetailAdmin", model)
                .Location(OrchardCoreConstants.DisplayType.DetailAdmin, "Content:1"));
        }

        return Combine(results);
    }
}
