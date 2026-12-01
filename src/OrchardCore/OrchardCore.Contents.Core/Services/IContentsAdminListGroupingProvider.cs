using System.Collections;
using OrchardCore.Admin;

namespace OrchardCore.Contents.Services;

/// <summary>
/// Defines database-side grouping for the content items admin list.
/// </summary>
public interface IContentsAdminListGroupingProvider : IAdminListGroupingProvider
{
    /// <summary>
    /// Returns a SQL expression for the group's string key, adding any required joins to the query.
    /// A null key gives the content item version a group of its own.
    /// </summary>
    /// <param name="context">The filtered query's SQL context.</param>
    string GetKeySql(ContentsAdminListGroupingContext context);

    /// <summary>
    /// Formats the stable group identifier used when rendering the page.
    /// </summary>
    /// <param name="key">The database group key, or null for a singleton.</param>
    /// <param name="documentId">A document in the group.</param>
    string GetGroupKey(string key, long documentId) => key ?? $"item:{documentId}";

    /// <summary>
    /// Gets the heading from the group's first matching item, including on continuation pages.
    /// </summary>
    /// <param name="key">The database group key, or null for a singleton.</param>
    /// <param name="firstDisplayText">The first matching item's display text in the selected order.</param>
    /// <param name="cancellationToken">The request cancellation token.</param>
    ValueTask<string> GetTitleAsync(string key, string firstDisplayText, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AdminListGroup>> IAdminListGroupingProvider.GroupAsync(IEnumerable source, CancellationToken cancellationToken)
        => throw new NotSupportedException("Content grouping must be paged in the database with QueryGroupedAsync.");
}
