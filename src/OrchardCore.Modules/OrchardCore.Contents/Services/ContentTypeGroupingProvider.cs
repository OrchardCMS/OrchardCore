using Microsoft.Extensions.Localization;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Records;
using OrchardCore.ContentTypes;
using OrchardCore.Localization.Data;

namespace OrchardCore.Contents.Services;

internal sealed class ContentTypeGroupingProvider : IContentsAdminListGroupingProvider
{
    private readonly IContentDefinitionManager _definitions;
    private readonly IDataLocalizer D;
    private readonly IStringLocalizer S;

    public ContentTypeGroupingProvider(IContentDefinitionManager definitions, IDataLocalizer dataLocalizer, IStringLocalizer<ContentTypeGroupingProvider> localizer)
    {
        _definitions = definitions;
        D = dataLocalizer;
        S = localizer;
    }

    public string Name => "ContentType";
    public LocalizedString DisplayName => S["Content type"];

    public string GetKeySql(ContentsAdminListGroupingContext context)
        => context.ContentColumn(nameof(ContentItemIndex.ContentType));

    public async ValueTask<string> GetTitleAsync(string key, string firstDisplayText, CancellationToken cancellationToken = default)
    {
        var definition = await _definitions.GetTypeDefinitionAsync(key);
        return D[definition?.DisplayName ?? key, DataLocalizationContext.ContentType].Value;
    }
}
