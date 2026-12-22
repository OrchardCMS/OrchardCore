using OrchardCore.ContentManagement.Metadata.Builders;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;

namespace OrchardCore.ContentTypes.Editors;

public class UpdateTypePartEditorContext : UpdateContentDefinitionEditorContext<ContentTypePartDefinitionBuilder>
{
    public UpdateTypePartEditorContext(
            ContentTypePartDefinitionBuilder builder,
            Shape model,
            string groupId,
            bool isNew,
            Shape layout,
            IUpdateModel updater)
        : base(builder, model, groupId, isNew, layout, updater)
    {
    }
}
