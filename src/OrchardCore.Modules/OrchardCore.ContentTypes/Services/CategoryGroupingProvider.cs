using System.Collections;
using Microsoft.Extensions.Localization;
using OrchardCore.Admin;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.ContentTypes.Models;
using OrchardCore.Localization.Data;

namespace OrchardCore.ContentTypes.Services;

internal sealed class CategoryGroupingProvider : IAdminListGroupingProvider
{
    private readonly IDataLocalizer D;
    private readonly IStringLocalizer S;

    public CategoryGroupingProvider(IDataLocalizer dataLocalizer, IStringLocalizer<CategoryGroupingProvider> localizer)
    {
        D = dataLocalizer;
        S = localizer;
    }

    public string Name => "Category";
    public LocalizedString DisplayName => S["Category"];

    // The content types without a category come last.
    public Task<IReadOnlyList<AdminListGroup>> GroupAsync(IEnumerable source, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<AdminListGroup>>(source.Cast<ContentTypeEntry>()
            .GroupBy(item => item.TypeDefinition.GetSettings<ContentTypeSettings>().Category?.Trim() ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .Select(group => new AdminListGroup
            {
                Key = group.Key,
                Title = group.Key.Length == 0 ? S["Uncategorized"].Value : D[group.Key, DataLocalizationContext.ContentType].Value,
                Source = group.ToArray(),
            })
            .OrderBy(group => group.Key.Length == 0)
            .ThenBy(group => group.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToArray());
}
