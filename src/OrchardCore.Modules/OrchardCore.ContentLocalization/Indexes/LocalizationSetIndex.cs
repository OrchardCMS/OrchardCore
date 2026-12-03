using OrchardCore.ContentLocalization.Models;
using OrchardCore.ContentManagement;
using YesSql.Indexes;

namespace OrchardCore.ContentLocalization.Indexes;

/// <summary>
/// Records the localization set of every content item version, including historical versions and items that aren't localized.
/// </summary>
public sealed class LocalizationSetIndex : MapIndex
{
    /// <summary>
    /// The indexed version's document identifier.
    /// </summary>
    public long DocumentId { get; set; }

    /// <summary>
    /// The localization set of this version, or <c>null</c> when it isn't localized.
    /// </summary>
    public string LocalizationSet { get; set; }
}

internal sealed class LocalizationSetIndexProvider : IndexProvider<ContentItem>
{
    public override void Describe(DescribeContext<ContentItem> context)
        => context.For<LocalizationSetIndex>()
            .ExclusiveToDocumentType()
            .SingleRecordPerDocument()
            .Map(item => new LocalizationSetIndex
            {
                LocalizationSet = item.TryGet<LocalizationPart>(out var part) && !string.IsNullOrEmpty(part.LocalizationSet)
                    ? part.LocalizationSet
                    : null,
            });
}
