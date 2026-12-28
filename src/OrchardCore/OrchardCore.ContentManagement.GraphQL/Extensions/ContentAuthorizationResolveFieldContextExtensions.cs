using GraphQL;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Contents;

namespace OrchardCore.ContentManagement.GraphQL;

/// <summary>
/// Provides methods to authorize the content items returned by GraphQL resolvers.
/// </summary>
public static class ContentAuthorizationResolveFieldContextExtensions
{
    /// <summary>
    /// Filters the given content items, keeping only those the current user is allowed to view.
    /// </summary>
    /// <param name="context">The context of the field being resolved.</param>
    /// <param name="contentItems">The content items to filter.</param>
    /// <returns>The content items the current user is allowed to view.</returns>
    /// <remarks>
    /// Apply it to the result of a data loader rather than inside of it, since the cache of a data loader is not per user.
    /// </remarks>
    public static async Task<IEnumerable<ContentItem>> FilterViewableContentItemsAsync(this IResolveFieldContext context, IEnumerable<ContentItem> contentItems)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (contentItems is null)
        {
            return [];
        }

        var authorizationService = context.RequestServices.GetRequiredService<IAuthorizationService>();
        var filtered = new List<ContentItem>();

        foreach (var contentItem in contentItems)
        {
            if (contentItem is null)
            {
                continue;
            }

            if (await authorizationService.AuthorizeAsync(context.User, CommonPermissions.ViewContent, contentItem))
            {
                filtered.Add(contentItem);
            }
        }

        return filtered;
    }

    /// <summary>
    /// Returns the given content item if the current user is allowed to view it, or <see langword="null"/> otherwise.
    /// </summary>
    /// <param name="context">The context of the field being resolved.</param>
    /// <param name="contentItem">The content item to authorize.</param>
    /// <returns>The content item, or <see langword="null"/> when the current user is not allowed to view it.</returns>
    public static async Task<ContentItem> GetViewableContentItemAsync(this IResolveFieldContext context, ContentItem contentItem)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (contentItem is null)
        {
            return null;
        }

        var authorizationService = context.RequestServices.GetRequiredService<IAuthorizationService>();

        if (!await authorizationService.AuthorizeAsync(context.User, CommonPermissions.ViewContent, contentItem))
        {
            return null;
        }

        return contentItem;
    }
}
