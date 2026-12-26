using System.Collections;
using Microsoft.Extensions.Localization;

namespace OrchardCore.Admin;

/// <summary>
/// Supplies one grouping option for a named admin list. Register it with AddAdminListGroupingProvider.
/// The list groups the items of the rendered page with the selected provider. A paged list keeps the rows of a group
/// on consecutive pages by ordering its query by the group key first, e.g. with IContentsAdminListGroupingProvider.
/// </summary>
public interface IAdminListGroupingProvider
{
    /// <summary>
    /// The stable option identifier used in URLs and preferences. "None" is reserved.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// The localized label of the provider in the menu of the Group button.
    /// </summary>
    LocalizedString DisplayName { get; }

    /// <summary>
    /// Groups the source without filtering out any items. Groups and their items are in display order.
    /// </summary>
    /// <param name="source">The items of the rendered page.</param>
    /// <param name="cancellationToken">The request cancellation token.</param>
    Task<IReadOnlyList<AdminListGroup>> GroupAsync(IEnumerable source, CancellationToken cancellationToken = default);
}
