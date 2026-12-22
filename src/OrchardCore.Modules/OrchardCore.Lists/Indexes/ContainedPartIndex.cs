using OrchardCore.ContentManagement;
using OrchardCore.Lists.Models;
using YesSql.Indexes;

namespace OrchardCore.Lists.Indexes;

public class ContainedPartIndex : MapIndex
{
    public const int MaxDisplayTextSize = 255;

    public string ListContentItemId { get; set; }

    public int Order { get; set; }

    public string ContentItemId { get; set; }

    public string ListContentType { get; set; }

    public string ListPartName { get; set; }

    public bool Published { get; set; }

    public bool Latest { get; set; }

    public string DisplayText { get; set; }
}

public class ContainedPartIndexProvider : IndexProvider<ContentItem>
{
    public override void Describe(DescribeContext<ContentItem> context)
    {
        // A content item has a single ContainedPart, so the contents admin list filtered on a list stays without grouping.
        context.For<ContainedPartIndex>()
            .ExclusiveToDocumentType()
            .SingleRecordPerDocument()
            .Map(contentItem =>
            {
                if (!contentItem.Latest && !contentItem.Published)
                {
                    return null;
                }

                if (!contentItem.TryGet<ContainedPart>(out var containedPart))
                {
                    return null;
                }

                var containedPartIndex = new ContainedPartIndex
                {
                    ContentItemId = contentItem.ContentItemId,
                    ListContentType = containedPart.ListContentType,
                    ListContentItemId = containedPart.ListContentItemId,
                    ListPartName = containedPart.ListPartName,
                    Order = containedPart.Order,
                    Published = contentItem.Published,
                    Latest = contentItem.Latest,
                };

                if (contentItem.DisplayText?.Length > ContainedPartIndex.MaxDisplayTextSize)
                {
                    containedPartIndex.DisplayText = TextHelper.Truncate(contentItem.DisplayText, ContainedPartIndex.MaxDisplayTextSize);
                }
                else
                {
                    containedPartIndex.DisplayText = contentItem.DisplayText;
                }

                return containedPartIndex;
            });
    }
}
