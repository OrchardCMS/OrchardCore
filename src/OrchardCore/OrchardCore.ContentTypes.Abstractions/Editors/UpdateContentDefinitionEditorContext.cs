using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.ModelBinding;

namespace OrchardCore.ContentTypes.Editors;

public class UpdateContentDefinitionEditorContext<TBuilder> : UpdateEditorContext
{
    public UpdateContentDefinitionEditorContext(
        TBuilder builder,
        Shape model,
        string groupId,
        bool isNew,
        Shape layout,
        IUpdateModel updater)
        : base(model, groupId, isNew, "", layout, updater)
    {
        Builder = builder;
    }

    public TBuilder Builder { get; private set; }
}
