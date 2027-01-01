using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Navigation.Core;
using OrchardCore.Notifications.Indexes;
using OrchardCore.Notifications.Models;
using YesSql;
using YesSql.Filters.Query;
using YesSql.Services;

namespace OrchardCore.Notifications;

public sealed class DefaultNotificationsAdminListFilterProvider : INotificationAdminListFilterProvider
{
    public void Build(QueryEngineBuilder<Notification> builder)
    {
        builder
            .WithNamedTerm("status", builder => builder
                .OneCondition((val, query, ctx) =>
                {
                    if (Enum.TryParse<NotificationStatus>(val, true, out var status))
                    {
                        switch (status)
                        {
                            case NotificationStatus.Read:
                                query.With<NotificationIndex>(x => x.IsRead);
                                break;
                            case NotificationStatus.Unread:
                                query.With<NotificationIndex>(x => !x.IsRead);
                                break;
                            default:
                                break;
                        }
                    }

                    return ValueTask.FromResult(query);
                })
                .MapTo<ListNotificationOptions>((val, model) =>
                {
                    if (Enum.TryParse<NotificationStatus>(val, true, out var status))
                    {
                        model.Status = status;
                    }
                })
                .MapFrom<ListNotificationOptions>((model) =>
                {
                    if (model.Status.HasValue)
                    {
                        return (true, model.Status.ToString());
                    }

                    return (false, string.Empty);
                })
                .AlwaysRun()
             )
            .WithNamedTerm("sort", builder => builder
                .OneCondition((val, query, ctx) =>
                {
                    if (Enum.TryParse<NotificationOrder>(val, true, out var sort) && sort == NotificationOrder.Oldest)
                    {
                        return ValueTask.FromResult<IQuery<Notification>>(query.With<NotificationIndex>().OrderBy(x => x.CreatedAtUtc));
                    }

                    return ValueTask.FromResult<IQuery<Notification>>(query.With<NotificationIndex>().OrderByDescending(x => x.CreatedAtUtc));
                })
                .MapTo<ListNotificationOptions>((val, model) =>
                {
                    if (Enum.TryParse<NotificationOrder>(val, true, out var sort))
                    {
                        model.OrderBy = sort;
                    }
                })
                .MapFrom<ListNotificationOptions>((model) =>
                {
                    if (model.OrderBy.HasValue)
                    {
                        return (true, model.OrderBy.ToString());
                    }

                    return (false, string.Empty);
                })
                .AlwaysRun()
            )
            .WithNamedTerm("type", builder => builder
                .OneCondition((val, query, ctx) =>
                {
                    if (!string.IsNullOrEmpty(val))
                    {
                        query.With<NotificationIndex>(x => x.Type == val);
                    }

                    return ValueTask.FromResult(query);
                })
                .MapTo<ListNotificationOptions>((val, model) =>
                {
                    model.Type = val;
                })
                .MapFrom<ListNotificationOptions>((model) =>
                {
                    if (!string.IsNullOrEmpty(model.Type))
                    {
                        return (true, model.Type);
                    }

                    return (false, string.Empty);
                })
            )
            .WithDefaultTerm("text", builder => builder
                .ManyCondition(
                        (val, query) => query.With<NotificationIndex>(x => x.Content.Contains(val, StringComparison.OrdinalIgnoreCase)),
                        (val, query) => query.With<NotificationIndex>(x => x.Content.NotContains(val, StringComparison.OrdinalIgnoreCase))
                )
            )
            // Always filter by owner to ensure we only query notification that belong to the current user.
            .WithDefaultTerm("owner", builder => builder
                .OneCondition((val, query, ctx) =>
                {
                    var context = (NotificationQueryContext)ctx;
                    var httpAccessor = context.ServiceProvider.GetRequiredService<IHttpContextAccessor>();

                    var userId = httpAccessor.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);

                    return ValueTask.FromResult<IQuery<Notification>>(query.With<NotificationIndex>(t => t.UserId == userId));
                })
                .AlwaysRun()
            );
    }
}
