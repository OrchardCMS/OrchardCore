using Microsoft.Extensions.Localization;
using OrchardCore.ContentLocalization.Indexes;
using OrchardCore.Contents.Services;

namespace OrchardCore.ContentLocalization.Services;

internal sealed class LocalizationSetGroupingProvider : IContentsAdminListGroupingProvider
{
    private readonly IStringLocalizer S;

    public LocalizationSetGroupingProvider(IStringLocalizer<LocalizationSetGroupingProvider> localizer)
    {
        S = localizer;
    }

    public string Name => "LocalizationSet";
    public LocalizedString DisplayName => S["Localization set"];

    public string GetKeySql(ContentsAdminListGroupingContext context)
        => context.LeftJoinColumn<LocalizationSetIndex>(nameof(LocalizationSetIndex.LocalizationSet));

    public string GetGroupKey(string key, long documentId) => key == null ? $"item:{documentId}" : $"set:{key}";

    public ValueTask<string> GetTitleAsync(string key, string firstDisplayText, CancellationToken cancellationToken = default)
        => ValueTask.FromResult(string.IsNullOrEmpty(firstDisplayText) ? S["Untitled"].Value : firstDisplayText);
}
