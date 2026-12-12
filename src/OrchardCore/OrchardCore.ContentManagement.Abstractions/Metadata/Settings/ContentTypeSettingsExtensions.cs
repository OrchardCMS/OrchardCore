using OrchardCore.ContentManagement.Metadata.Builders;

namespace OrchardCore.ContentManagement.Metadata.Settings;

public static class ContentTypeSettingsExtensions
{
    public static ContentTypeDefinitionBuilder Creatable(this ContentTypeDefinitionBuilder builder)
        => builder.MergeSettings<ContentTypeSettings>(s => s.Creatable = true);

    public static ContentTypeDefinitionBuilder Listable(this ContentTypeDefinitionBuilder builder)
        => builder.MergeSettings<ContentTypeSettings>(s => s.Listable = true);

    public static ContentTypeDefinitionBuilder Draftable(this ContentTypeDefinitionBuilder builder)
        => builder.MergeSettings<ContentTypeSettings>(s => s.Draftable = true);

    public static ContentTypeDefinitionBuilder Versionable(this ContentTypeDefinitionBuilder builder)
        => builder.MergeSettings<ContentTypeSettings>(s => s.Versionable = true);

    public static ContentTypeDefinitionBuilder Securable(this ContentTypeDefinitionBuilder builder)
        => builder.MergeSettings<ContentTypeSettings>(s => s.Securable = true);

    public static ContentTypeDefinitionBuilder NotCreatable(this ContentTypeDefinitionBuilder builder)
        => builder.MergeSettings<ContentTypeSettings>(s => s.Creatable = false);

    public static ContentTypeDefinitionBuilder NotListable(this ContentTypeDefinitionBuilder builder)
        => builder.MergeSettings<ContentTypeSettings>(s => s.Listable = false);

    public static ContentTypeDefinitionBuilder NotDraftable(this ContentTypeDefinitionBuilder builder)
        => builder.MergeSettings<ContentTypeSettings>(s => s.Draftable = false);

    public static ContentTypeDefinitionBuilder NotVersionable(this ContentTypeDefinitionBuilder builder)
        => builder.MergeSettings<ContentTypeSettings>(s => s.Versionable = false);

    public static ContentTypeDefinitionBuilder NotSecurable(this ContentTypeDefinitionBuilder builder)
        => builder.MergeSettings<ContentTypeSettings>(s => s.Securable = false);

    public static ContentTypeDefinitionBuilder Stereotype(this ContentTypeDefinitionBuilder builder, string stereotype)
    {
        return builder.MergeSettings<ContentTypeSettings>(x => x.Stereotype = stereotype);
    }

    public static ContentTypeDefinitionBuilder WithDescription(this ContentTypeDefinitionBuilder builder, string description)
    {
        return builder.MergeSettings<ContentTypeSettings>(x => x.Description = description);
    }

    public static ContentTypeDefinitionBuilder WithCategory(this ContentTypeDefinitionBuilder builder, string category)
    {
        return builder.MergeSettings<ContentTypeSettings>(x => x.Category = category);
    }

    public static ContentTypeDefinitionBuilder WithThumbnailPath(this ContentTypeDefinitionBuilder builder, string thumbnailPath)
    {
        return builder.MergeSettings<ContentTypeSettings>(x => x.ThumbnailPath = thumbnailPath);
    }
}
