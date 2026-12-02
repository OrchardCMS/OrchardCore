using OrchardCore.ContentManagement;
using OrchardCore.Contents.ViewModels;
using OrchardCore.DisplayManagement.ModelBinding;
using YesSql;

namespace OrchardCore.Contents.Services;

/// <summary>
/// Builds the content admin list's filtered and ordered queries.
/// </summary>
public interface IContentsAdminListQueryService
{
    /// <summary>
    /// Builds the authorized, filtered and ordered document query.
    /// </summary>
    /// <param name="model">The content list options.</param>
    /// <param name="updater">The update model.</param>
    Task<IQuery<ContentItem>> QueryAsync(ContentOptionsViewModel model, IUpdateModel updater);
}
