using OrchardCore.ContentManagement.Metadata;
using OrchardCore.Contents.Workflows.Activities;
using OrchardCore.Contents.Workflows.ViewModels;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Localization;

namespace OrchardCore.Contents.Workflows.Drivers;

public sealed class ContentDraftSavedEventDisplayDriver : ContentEventDisplayDriver<ContentDraftSavedEvent, ContentDraftSavedEventViewModel>
{
    public ContentDraftSavedEventDisplayDriver(
        IContentDefinitionManager contentDefinitionManager)
        : base(contentDefinitionManager)
    {
    }

    public override IDisplayResult Edit(ContentDraftSavedEvent activity, BuildEditorContext context)
    {
        return Initialize<ContentDraftSavedEventViewModel>("ContentDraftSavedEvent_Fields_Edit", model => EditActivityAsync(activity, model))
            .Location(l => l.Zone("Content", "1").Card(CommonLocalizationSources.ContentTypes, "10"));
    }
}
