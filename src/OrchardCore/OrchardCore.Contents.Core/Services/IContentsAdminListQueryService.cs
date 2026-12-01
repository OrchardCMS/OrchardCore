using OrchardCore.ContentManagement;
using OrchardCore.Contents.ViewModels;
using OrchardCore.DisplayManagement.ModelBinding;
using YesSql;

namespace OrchardCore.Contents.Services;

/// <summary>
/// Builds the content admin list's filtered, ordered queries and grouping metadata.
/// </summary>
public interface IContentsAdminListQueryService
{
    /// <summary>
    /// Builds the authorized, filtered and ordered document query.
    /// </summary>
    /// <param name="model">The content list options.</param>
    /// <param name="updater">The update model.</param>
    Task<IQuery<ContentItem>> QueryAsync(ContentOptionsViewModel model, IUpdateModel updater);

    /// <summary>
    /// Groups filtered index rows in the database and returns only the requested absolute row page.
    /// Implementations must apply the same authorization and filters as <see cref="QueryAsync"/>.
    /// </summary>
    /// <param name="model">The content list options.</param>
    /// <param name="updater">The update model.</param>
    /// <param name="provider">The database-side grouping provider.</param>
    /// <param name="skip">The number of grouped rows before the page.</param>
    /// <param name="take">The maximum number of rows to return.</param>
    /// <param name="maxPagedCount">The maximum accessible row count, or zero for no cap.</param>
    /// <param name="cancellationToken">The request cancellation token.</param>
    Task<ContentsAdminListPage> QueryGroupedAsync(ContentOptionsViewModel model, IUpdateModel updater,
        IContentsAdminListGroupingProvider provider, int skip, int take, int maxPagedCount = 0, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("This content query service must implement database-paged grouping.");
}
