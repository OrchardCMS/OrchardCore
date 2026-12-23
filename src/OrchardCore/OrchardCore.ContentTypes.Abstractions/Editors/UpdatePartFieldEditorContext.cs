using OrchardCore.ContentManagement.Metadata.Builders;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;

namespace OrchardCore.ContentTypes.Editors;

public class UpdatePartFieldEditorContext : UpdateContentDefinitionEditorContext<ContentPartFieldDefinitionBuilder>
{
    public UpdatePartFieldEditorContext(
            ContentPartFieldDefinitionBuilder builder,
            Shape model,
            string groupId,
            bool isNew,
            Shape layout,
            IUpdateModel updater)
        : base(builder, model, groupId, isNew, layout, updater)
    {
    }
}
