using OrchardCore.ContentTypes.ViewModels;
using OrchardCore.DisplayManagement;

namespace OrchardCore.Widgets;

internal static class ContentCardAlternatesFactory
{
    private static readonly AlternateCache<CardKey> s_edit = new(static key => BuildAlternates("ContentCard_Edit", key));
    private static readonly AlternateCache<CardKey> s_frame = new(static key => BuildAlternates("ContentCard_Frame", key));
    private static readonly AlternateCache<string> s_fieldsEdit = new(static collectionType => [collectionType + "_Fields_Edit"]);

    public static AlternateSet GetEditAlternates(ContentCardViewModel card)
        => s_edit.Get(CardKey.Create(card));

    public static AlternateSet GetFrameAlternates(ContentCardViewModel card)
        => s_frame.Get(CardKey.Create(card));

    public static AlternateSet GetFieldsEditAlternates(string collectionType)
        => s_fieldsEdit.Get(collectionType);

    private static AlternateSet BuildAlternates(string shapeType, CardKey key)
    {
        AlternateSet alternates =
        [
            $"{shapeType}__{key.CollectionType}",
            $"{shapeType}__{key.ContentType}",
            $"{shapeType}__{key.CollectionType}__{key.ContentType}",
        ];

        if (string.IsNullOrWhiteSpace(key.ParentContentType))
        {
            return alternates;
        }

        alternates = alternates.AddRange(
        [
            $"{shapeType}__{key.ParentContentType}__{key.CollectionType}",
            $"{shapeType}__{key.ParentContentType}__{key.ContentType}",
            $"{shapeType}__{key.ParentContentType}__{key.CollectionType}__{key.ContentType}",
        ]);

        if (string.IsNullOrWhiteSpace(key.NamedPart) || key.NamedPart == key.CollectionType)
        {
            return alternates;
        }

        return alternates.AddRange(
        [
            $"{shapeType}__{key.ParentContentType}__{key.NamedPart}",
            $"{shapeType}__{key.ParentContentType}__{key.NamedPart}__{key.ContentType}",
        ]);
    }

    private readonly record struct CardKey(string CollectionType, string ContentType, string ParentContentType, string NamedPart)
    {
        public static CardKey Create(ContentCardViewModel card)
            => new(
                card.CollectionShapeType ?? string.Empty,
                card.ContentItem?.ContentType ?? string.Empty,
                card.ParentContentType ?? string.Empty,
                card.CollectionPartName ?? string.Empty);
    }
}
