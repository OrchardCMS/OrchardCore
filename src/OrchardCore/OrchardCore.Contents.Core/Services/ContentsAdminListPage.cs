using OrchardCore.Admin;

namespace OrchardCore.Contents.Services;

/// <summary>
/// A database-paged result containing only this page's content index rows and group headings.
/// </summary>
public sealed class ContentsAdminListPage
{
    /// <summary>
    /// The matching row count, bounded by the configured maximum paged count when set.
    /// </summary>
    public int TotalCount { get; init; }

    /// <summary>
    /// Groups represented on this page, with full filtered group counts and page-only index sources.
    /// </summary>
    public IReadOnlyList<AdminListGroup> Groups { get; init; } = [];
}
